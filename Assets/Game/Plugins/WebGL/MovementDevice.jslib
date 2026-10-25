mergeInto(LibraryManager.library, {
  LumberjackIsTouchDevice: function () {
    var ua = navigator.userAgent || '';
    return /Android|iPhone|iPad|iPod|Mobile/i.test(ua) ||
      (/Macintosh/i.test(ua) && navigator.maxTouchPoints > 1) ? 1 : 0;
  }
});
