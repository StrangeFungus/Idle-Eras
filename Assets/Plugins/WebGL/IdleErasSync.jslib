mergeInto(LibraryManager.library, {
  IdleEras_SyncFS: function () {
    FS.syncfs(false, function (err) {
      if (err) {
        console.warn("Idle Eras save sync failed: " + err);
      }
    });
  }
});
