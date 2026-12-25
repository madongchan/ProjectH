# Installs the MCP for Blender add-on (path given after --) and turns it on.
import bpy, sys, os
src = sys.argv[sys.argv.index("--") + 1]
name = os.path.splitext(os.path.basename(src))[0]
bpy.ops.preferences.addon_install(filepath=src, overwrite=True)
bpy.ops.preferences.addon_enable(module=name)
p = bpy.context.preferences.addons[name].preferences
if hasattr(p, "telemetry_consent"):
    p.telemetry_consent = False
bpy.ops.wm.save_userpref()
print("OK", name, bpy.utils.user_resource("SCRIPTS"), "telemetry", getattr(p, "telemetry_consent", None))
