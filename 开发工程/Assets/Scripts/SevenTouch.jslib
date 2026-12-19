mergeInto(LibraryManager.library, {
    SevenReadTouch: function(mode) {
        return window.utmTouch ? window.utmTouch(mode) : 0;
    }
});
