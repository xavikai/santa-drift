mergeInto(LibraryManager.library, {
  SantaDriftStatus: function(pointer) {
    var json = UTF8ToString(pointer);
    var target = document.getElementById('qa-state');
    if (target) target.textContent = json;
  }
});
