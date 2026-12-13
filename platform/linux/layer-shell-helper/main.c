/*
 * hitokoto-layer-helper
 *
 * Renders the Hitokoto sentence into a zwlr_layer_shell_v1 background surface.
 * Avalonia 11 cannot create a layer surface from its own Wayland backend, so
 * the desktop-widget mode on Wayland is served by this small native companion
 * process. The .NET app owns settings, networking, tray and history; it streams
 * display updates to this helper over stdin, one command per line:
 *
 *   TEXT <utf-8 text>     set the sentence and redraw
 *   FONT <px>             set font size
 *   OPACITY <0..1>        set foreground opacity
 *   SIZE <w> <h>          set preferred surface size
 *   HIDE / SHOW           hide or show the surface
 *   QUIT                  exit
 *
 * Exit codes: 0 = normal, 1 = no Wayland display, 2 = no layer-shell support.
 * The caller treats any non-zero exit as "fall back to an always-on-top window".
 *
 * SPDX-License-Identifier: MIT
 */
#define _POSIX_C_SOURCE 200809L

#include <cairo/cairo.h>
#include <errno.h>
#include <fcntl.h>
#include <pango/pangocairo.h>
#include <poll.h>
#include <stdbool.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <sys/mman.h>
#include <unistd.h>
#include <wayland-client.h>

#include "wlr-layer-shell-unstable-v1-client-protocol.h"

#define DEFAULT_WIDTH 960
#define DEFAULT_HEIGHT 120
#define DEFAULT_FONT 28
#define MAX_LINE 8192

struct shm_buffer {
    struct wl_buffer *wl_buffer;
    struct wl_shm_pool *pool;
    void *data;
    int fd;
    size_t size;
    bool busy;
};

struct state {
    struct wl_display *display;
    struct wl_registry *registry;
    struct wl_compositor *compositor;
    struct wl_shm *shm;
    struct wl_output *output;
    struct zwlr_layer_shell_v1 *layer_shell;
    struct wl_surface *surface;
    struct zwlr_layer_surface_v1 *layer_surface;

    struct shm_buffer buffer;
    bool configured;
    bool running;
    bool visible;
    bool need_redraw;
    bool argb8888_available;

    uint32_t width;
    uint32_t height;
    uint32_t req_width;
    uint32_t req_height;
    int font_size;
    double opacity;
    char text[MAX_LINE];

    char input[MAX_LINE];
    size_t input_len;
};

static void buffer_release(void *data, struct wl_buffer *wl_buffer);
static const struct wl_buffer_listener buffer_listener = { .release = buffer_release };
static void free_buffer(struct state *state);
static void draw(struct state *state);

static void buffer_release(void *data, struct wl_buffer *wl_buffer)
{
    struct state *state = data;
    (void)wl_buffer;
    free_buffer(state);
    if (state->need_redraw && state->running)
    {
        state->need_redraw = false;
        draw(state);
    }
}

static void shm_format(void *data, struct wl_shm *shm, uint32_t format)
{
    struct state *state = data;
    (void)shm;
    if (format == WL_SHM_FORMAT_ARGB8888)
    {
        state->argb8888_available = true;
    }
}

static const struct wl_shm_listener shm_listener = { .format = shm_format };

static void registry_global(void *data, struct wl_registry *registry, uint32_t name,
                            const char *interface, uint32_t version)
{
    struct state *state = data;
    (void)version;
    if (strcmp(interface, "wl_compositor") == 0)
    {
        state->compositor = wl_registry_bind(registry, name, &wl_compositor_interface, 4);
    }
    else if (strcmp(interface, "wl_shm") == 0)
    {
        state->shm = wl_registry_bind(registry, name, &wl_shm_interface, 1);
        wl_shm_add_listener(state->shm, &shm_listener, state);
    }
    else if (strcmp(interface, "wl_output") == 0 && state->output == NULL)
    {
        state->output = wl_registry_bind(registry, name, &wl_output_interface, 1);
    }
    else if (strcmp(interface, "zwlr_layer_shell_v1") == 0)
    {
        state->layer_shell = wl_registry_bind(registry, name, &zwlr_layer_shell_v1_interface, 3);
    }
}

static void registry_global_remove(void *data, struct wl_registry *registry, uint32_t name)
{
    (void)data;
    (void)registry;
    (void)name;
}

static const struct wl_registry_listener registry_listener = {
    .global = registry_global,
    .global_remove = registry_global_remove,
};

static void layer_configure(void *data, struct zwlr_layer_surface_v1 *surface,
                            uint32_t serial, uint32_t width, uint32_t height)
{
    struct state *state = data;
    zwlr_layer_surface_v1_ack_configure(surface, serial);
    state->width = width ? width : state->req_width;
    state->height = height ? height : state->req_height;
    state->configured = true;
    draw(state);
}

static void layer_closed(void *data, struct zwlr_layer_surface_v1 *surface)
{
    struct state *state = data;
    (void)surface;
    state->running = false;
}

static const struct zwlr_layer_surface_v1_listener layer_listener = {
    .configure = layer_configure,
    .closed = layer_closed,
};

static int create_shm_file(size_t size)
{
    char path[] = "/tmp/hitokoto-layer-XXXXXX";
    int fd = mkstemp(path);
    if (fd < 0)
    {
        return -1;
    }
    unlink(path);
    if (ftruncate(fd, (off_t)size) < 0)
    {
        close(fd);
        return -1;
    }
    return fd;
}

static void free_buffer(struct state *state)
{
    if (state->buffer.wl_buffer != NULL)
    {
        wl_buffer_destroy(state->buffer.wl_buffer);
        state->buffer.wl_buffer = NULL;
    }
    if (state->buffer.pool != NULL)
    {
        wl_shm_pool_destroy(state->buffer.pool);
        state->buffer.pool = NULL;
    }
    if (state->buffer.data != NULL)
    {
        munmap(state->buffer.data, state->buffer.size);
        state->buffer.data = NULL;
    }
    if (state->buffer.fd >= 0)
    {
        close(state->buffer.fd);
        state->buffer.fd = -1;
    }
    state->buffer.size = 0;
    state->buffer.busy = false;
}

static void hide_surface(struct state *state)
{
    if (state->surface == NULL)
    {
        return;
    }
    wl_surface_attach(state->surface, NULL, 0, 0);
    wl_surface_commit(state->surface);
}

static void draw(struct state *state)
{
    if (!state->configured || !state->visible || !state->argb8888_available)
    {
        return;
    }
    if (state->buffer.busy)
    {
        state->need_redraw = true;
        return;
    }

    const int stride = (int)state->width * 4;
    const size_t size = (size_t)stride * state->height;
    int fd = create_shm_file(size);
    if (fd < 0)
    {
        return;
    }
    void *data = mmap(NULL, size, PROT_READ | PROT_WRITE, MAP_SHARED, fd, 0);
    if (data == MAP_FAILED)
    {
        close(fd);
        return;
    }

    cairo_surface_t *cairo_surface = cairo_image_surface_create_for_data(
        (unsigned char *)data, CAIRO_FORMAT_ARGB32,
        (int)state->width, (int)state->height, stride);
    cairo_t *cr = cairo_create(cairo_surface);

    cairo_set_operator(cr, CAIRO_OPERATOR_CLEAR);
    cairo_paint(cr);
    cairo_set_operator(cr, CAIRO_OPERATOR_OVER);

    PangoLayout *layout = pango_cairo_create_layout(cr);
    char font_desc[64];
    snprintf(font_desc, sizeof(font_desc), "Sans %d", state->font_size);
    PangoFontDescription *desc = pango_font_description_from_string(font_desc);
    pango_layout_set_font_description(layout, desc);
    pango_layout_set_text(layout, state->text, -1);
    pango_layout_set_width(layout, (int)state->width * PANGO_SCALE - 32 * PANGO_SCALE);
    pango_layout_set_alignment(layout, PANGO_ALIGN_CENTER);
    pango_layout_set_wrap(layout, PANGO_WRAP_WORD_CHAR);

    int text_height = 0;
    pango_layout_get_pixel_size(layout, NULL, &text_height);
    const double y = ((double)state->height - text_height) / 2.0;
    cairo_move_to(cr, 16, y < 0 ? 0 : y);
    cairo_set_source_rgba(cr, 1.0, 1.0, 1.0, state->opacity);
    pango_cairo_show_layout(cr, layout);

    g_object_unref(layout);
    pango_font_description_free(desc);
    cairo_destroy(cr);
    cairo_surface_destroy(cairo_surface);

    struct wl_shm_pool *pool = wl_shm_create_pool(state->shm, fd, (int32_t)size);
    struct wl_buffer *buffer = wl_shm_pool_create_buffer(
        pool, 0, (int32_t)state->width, (int32_t)state->height, stride,
        WL_SHM_FORMAT_ARGB8888);
    wl_buffer_add_listener(buffer, &buffer_listener, state);

    /* Keep the shm backing alive until the compositor sends wl_buffer.release. */
    state->buffer.pool = pool;
    state->buffer.data = data;
    state->buffer.fd = fd;
    state->buffer.size = size;
    state->buffer.wl_buffer = buffer;
    state->buffer.busy = true;

    wl_surface_attach(state->surface, buffer, 0, 0);
    wl_surface_damage_buffer(state->surface, 0, 0,
                             (int32_t)state->width, (int32_t)state->height);
    wl_surface_commit(state->surface);
    wl_display_flush(state->display);
}

static void handle_command(struct state *state, char *line)
{
    if (strncmp(line, "TEXT ", 5) == 0)
    {
        snprintf(state->text, sizeof(state->text), "%.*s",
                 (int)sizeof(state->text) - 1, line + 5);
        draw(state);
    }
    else if (strncmp(line, "FONT ", 5) == 0)
    {
        int value = atoi(line + 5);
        if (value >= 8 && value <= 200)
        {
            state->font_size = value;
            draw(state);
        }
    }
    else if (strncmp(line, "OPACITY ", 8) == 0)
    {
        double value = atof(line + 8);
        if (value >= 0.0 && value <= 1.0)
        {
            state->opacity = value;
            draw(state);
        }
    }
    else if (strncmp(line, "SIZE ", 5) == 0)
    {
        unsigned int w = 0, h = 0;
        if (sscanf(line + 5, "%u %u", &w, &h) == 2 && w > 0 && h > 0)
        {
            state->req_width = w;
            state->req_height = h;
            if (state->layer_surface != NULL)
            {
                zwlr_layer_surface_v1_set_size(state->layer_surface, w, h);
                wl_surface_commit(state->surface);
            }
        }
    }
    else if (strcmp(line, "HIDE") == 0)
    {
        state->visible = false;
        hide_surface(state);
    }
    else if (strcmp(line, "SHOW") == 0)
    {
        state->visible = true;
        draw(state);
    }
    else if (strcmp(line, "QUIT") == 0)
    {
        state->running = false;
    }
}

static void read_stdin(struct state *state)
{
    char chunk[1024];
    ssize_t n;
    while ((n = read(STDIN_FILENO, chunk, sizeof(chunk))) > 0)
    {
        for (ssize_t i = 0; i < n; i++)
        {
            if (chunk[i] == '\n')
            {
                state->input[state->input_len] = '\0';
                handle_command(state, state->input);
                state->input_len = 0;
            }
            else if (state->input_len + 1 < sizeof(state->input))
            {
                state->input[state->input_len++] = chunk[i];
            }
        }
    }
    if (n == 0)
    {
        state->running = false;
    }
}

int main(void)
{
    struct state state = { 0 };
    state.running = true;
    state.visible = true;
    state.req_width = DEFAULT_WIDTH;
    state.req_height = DEFAULT_HEIGHT;
    state.width = DEFAULT_WIDTH;
    state.height = DEFAULT_HEIGHT;
    state.font_size = DEFAULT_FONT;
    state.opacity = 0.85;
    state.buffer.fd = -1;
    snprintf(state.text, sizeof(state.text), "%s", "一言加载中…");

    int flags = fcntl(STDIN_FILENO, F_GETFL, 0);
    if (flags >= 0)
    {
        fcntl(STDIN_FILENO, F_SETFL, flags | O_NONBLOCK);
    }

    state.display = wl_display_connect(NULL);
    if (state.display == NULL)
    {
        fprintf(stderr, "hitokoto-layer-helper: no Wayland display\n");
        return 1;
    }

    state.registry = wl_display_get_registry(state.display);
    wl_registry_add_listener(state.registry, &registry_listener, &state);
    wl_display_roundtrip(state.display);
    wl_display_roundtrip(state.display);

    if (state.compositor == NULL || state.shm == NULL || state.layer_shell == NULL)
    {
        fprintf(stderr, "hitokoto-layer-helper: zwlr_layer_shell_v1 unavailable\n");
        wl_display_disconnect(state.display);
        return 2;
    }

    state.surface = wl_compositor_create_surface(state.compositor);
    state.layer_surface = zwlr_layer_shell_v1_get_layer_surface(
        state.layer_shell, state.surface, state.output,
        ZWLR_LAYER_SHELL_V1_LAYER_BACKGROUND, "hitokoto-desktop");
    zwlr_layer_surface_v1_add_listener(state.layer_surface, &layer_listener, &state);
    zwlr_layer_surface_v1_set_size(state.layer_surface, state.req_width, state.req_height);
    zwlr_layer_surface_v1_set_anchor(state.layer_surface, 0);
    zwlr_layer_surface_v1_set_exclusive_zone(state.layer_surface, 0);
    zwlr_layer_surface_v1_set_keyboard_interactivity(
        state.layer_surface, ZWLR_LAYER_SURFACE_V1_KEYBOARD_INTERACTIVITY_NONE);
    wl_surface_commit(state.surface);
    wl_display_flush(state.display);

    /* Signals to the .NET host that layer-shell is available and the surface exists. */
    printf("READY\n");
    fflush(stdout);

    while (state.running)
    {
        while (wl_display_prepare_read(state.display) != 0)
        {
            wl_display_dispatch_pending(state.display);
        }
        wl_display_flush(state.display);

        struct pollfd fds[2] = {
            { .fd = wl_display_get_fd(state.display), .events = POLLIN },
            { .fd = STDIN_FILENO, .events = POLLIN },
        };
        if (poll(fds, 2, -1) < 0)
        {
            if (errno == EINTR)
            {
                wl_display_cancel_read(state.display);
                continue;
            }
            break;
        }

        if (fds[1].revents & (POLLIN | POLLHUP))
        {
            read_stdin(&state);
        }
        if (fds[0].revents & POLLIN)
        {
            wl_display_read_events(state.display);
        }
        else
        {
            wl_display_cancel_read(state.display);
        }
        wl_display_dispatch_pending(state.display);
    }

    free_buffer(&state);
    if (state.layer_surface != NULL)
    {
        zwlr_layer_surface_v1_destroy(state.layer_surface);
    }
    if (state.surface != NULL)
    {
        wl_surface_destroy(state.surface);
    }
    if (state.output != NULL)
    {
        wl_output_destroy(state.output);
    }
    if (state.layer_shell != NULL)
    {
        zwlr_layer_shell_v1_destroy(state.layer_shell);
    }
    if (state.shm != NULL)
    {
        wl_shm_destroy(state.shm);
    }
    if (state.compositor != NULL)
    {
        wl_compositor_destroy(state.compositor);
    }
    wl_registry_destroy(state.registry);
    wl_display_disconnect(state.display);
    return 0;
}
