/* Stands in for two libraries that openbox links to and that this test desktop has no need of:
   the "starting…" cursor, and window titles drawn through Xft. */
#include <stddef.h>
void *pango_cairo_font_map_get_default(void); void *pango_font_map_create_context(void *);
void *pango_xft_get_context(void *d, int s) { return pango_font_map_create_context(pango_cairo_font_map_get_default()); }
void pango_xft_render_layout_line(void) {} void pango_xft_render_layout(void) {}
#define N(f) void *f(void) { return NULL; }
N(sn_display_new) N(sn_display_process_event) N(sn_display_unref) N(sn_launcher_context_complete) N(sn_launcher_context_get_initiated)
N(sn_launcher_context_get_startup_id) N(sn_launcher_context_initiate) N(sn_launcher_context_new) N(sn_launcher_context_ref)
N(sn_launcher_context_set_binary_name) N(sn_launcher_context_set_description) N(sn_launcher_context_set_icon_name) N(sn_launcher_context_set_name)
N(sn_launcher_context_set_wmclass) N(sn_launcher_context_set_workspace) N(sn_launcher_context_unref) N(sn_monitor_context_new)
N(sn_monitor_context_unref) N(sn_monitor_event_get_startup_sequence) N(sn_monitor_event_get_type) N(sn_startup_sequence_complete)
N(sn_startup_sequence_get_binary_name) N(sn_startup_sequence_get_id) N(sn_startup_sequence_get_timestamp) N(sn_startup_sequence_get_wmclass)
N(sn_startup_sequence_get_workspace) N(sn_startup_sequence_ref) N(sn_startup_sequence_unref)
