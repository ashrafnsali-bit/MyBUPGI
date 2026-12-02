mergeInto(LibraryManager.library, {
  MyBUPGI_Track: function (namePtr, propsPtr) {
    try {
      if (typeof window.mybupgiTrack === "function") {
        window.mybupgiTrack(UTF8ToString(namePtr), propsPtr ? UTF8ToString(propsPtr) : "");
      }
    } catch (e) {}
  },

  MyBUPGI_CloseOverlays: function () {
    try {
      if (typeof window.mybupgiCloseOverlays === "function") window.mybupgiCloseOverlays();
    } catch (e) {}
  }
});
