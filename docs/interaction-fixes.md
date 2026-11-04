# Interaction fixes

The user requested visible-only island formation, generous checkbox and resize hit areas, a pin picker limited to open taskbar applications, and notes that stay above their pinned window. Publish the complete source to TallMilk/Stickynets after verification. Preserve saved notes and the native lightweight architecture.

Visibility means a rendered note surface that is not hidden, minimized, cloaked, or covered at the intended drop point. Automatic collection must use the frontmost eligible window under the pointer after excluding the dragged surface. Explicit island creation must offer only currently displayed notes. Groups continue to offer every saved note.

Pinning may select a minimized taskbar window; selecting it restores the target and reveals the note together. Background utilities, tool windows, cloaked UWP duplicates, and owned non-taskbar windows are excluded. Existing attachment matching must still reconnect recreated targets.
