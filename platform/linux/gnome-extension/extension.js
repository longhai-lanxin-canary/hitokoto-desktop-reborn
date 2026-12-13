/* GNOME Shell extension skeleton.
 * Mutter has no zwlr-layer-shell-v1 support. This extension is the GNOME-side
 * adapter that lowers Hitokoto's window below normal windows. It is intentionally
 * minimal here; the D-Bus protocol and window matching will be implemented in the
 * Linux platform package. */
import Gio from 'gi://Gio';

export default class HitokotoDesktopLayerExtension {
    enable() {
        this._dbus = Gio.DBusExportedObject.wrapJSObject(
            '<node><interface name="com.github.hitokoto.DesktopLayer"><method name="Lower"><arg name="window" type="u" direction="in"/></method></interface></node>',
            {
                Lower: (xid) => {
                    const actor = global.get_window_actors().find(a => a.get_meta_window()?.get_xid() === xid);
                    if (actor) {
                        actor.get_meta_window().lower();
                    }
                }
            });
        this._dbus.export(Gio.DBus.session, '/com/github/hitokoto/DesktopLayer');
    }

    disable() {
        this._dbus?.unexport();
        this._dbus = null;
    }
}
