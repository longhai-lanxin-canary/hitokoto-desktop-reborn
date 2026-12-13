/* GNOME Shell extension for Hitokoto Desktop's desktop-widget mode.
 *
 * Mutter does not implement zwlr-layer-shell-v1, so there is no background
 * layer a regular client can use. The .NET app marks its XWayland window with
 * EWMH _NET_WM_WINDOW_TYPE_DESKTOP / _NET_WM_STATE_BELOW / STICKY /
 * SKIP_TASKBAR (see X11DesktopLayer.cs); Mutter still tends to raise the window
 * when it is clicked or when windows are restacked. This extension keeps the
 * widget at the bottom of the stack.
 *
 * This is an approximation: GNOME cannot offer the exact wlroots background
 * layer behaviour. The app falls back to an always-on-top window if the
 * extension is not installed.
 *
 * D-Bus: org.gnome.Shell /com/github/hitokoto/DesktopLayer
 *        com.github.hitokoto.DesktopLayer.{Register,Unregister,SetEnabled}
 *
 * SPDX-License-Identifier: MIT
 */
import Gio from 'gi://Gio';
import GLib from 'gi://GLib';

const DBUS_PATH = '/com/github/hitokoto/DesktopLayer';
const DBUS_XML = `<node>
  <interface name="com.github.hitokoto.DesktopLayer">
    <method name="Register"><arg name="xid" type="u" direction="in"/></method>
    <method name="Unregister"><arg name="xid" type="u" direction="in"/></method>
    <method name="SetEnabled"><arg name="enabled" type="b" direction="in"/></method>
  </interface>
</node>`;

const WM_CLASS_HINT = 'hitokoto';

export default class HitokotoDesktopLayerExtension {
    enable() {
        this._xids = new Set();
        this._enabled = true;

        this._dbus = Gio.DBusExportedObject.wrapJSObject(DBUS_XML, {
            Register: (xid) => this._xids.add(Number(xid)),
            Unregister: (xid) => this._xids.delete(Number(xid)),
            SetEnabled: (enabled) => {
                this._enabled = Boolean(enabled);
                if (this._enabled)
                    this._reapply();
            },
        });
        this._dbus.export(Gio.DBus.session, DBUS_PATH);

        // Polling is deliberate: Mutter's stacking signals differ between Shell
        // releases and XWayland windows are restacked for many unrelated reasons.
        this._timer = GLib.timeout_add_seconds(GLib.PRIORITY_DEFAULT, 2, () => {
            this._reapply();
            return GLib.SOURCE_CONTINUE;
        });
        this._reapply();
    }

    disable() {
        if (this._timer) {
            GLib.Source.remove(this._timer);
            this._timer = 0;
        }
        this._dbus?.unexport();
        this._dbus = null;
        this._xids?.clear();
        this._xids = null;
        this._enabled = false;
    }

    _matches(win) {
        if (!win)
            return false;

        const xid = win.get_xid?.();
        if (xid && this._xids.has(Number(xid)))
            return true;

        const wmClass = (win.get_wm_class?.() ?? '').toLowerCase();
        return wmClass.includes(WM_CLASS_HINT);
    }

    _reapply() {
        if (!this._enabled)
            return;

        for (const actor of global.get_window_actors()) {
            const win = actor.get_meta_window();
            if (!this._matches(win))
                continue;
            try {
                win.unmake_above?.();
                win.lower();
            } catch (e) {
                // A window can disappear between enumeration and restacking.
            }
        }
    }
}
