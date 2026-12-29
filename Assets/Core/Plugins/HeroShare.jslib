mergeInto(LibraryManager.library, {
  HeroShareText: function (pointer) {
    var text = UTF8ToString(pointer);
    if (window.heroShare) window.heroShare(text);
    else if (navigator.clipboard) navigator.clipboard.writeText(text + "\n" + location.href).catch(function () {});
  },
  HeroPadInset: function () { return window.heroPadInset ? window.heroPadInset() : -1; },
  HeroPadTextEnd: function () { return window.heroPadTextEnd ? window.heroPadTextEnd() : -1; },
  HeroPadTalk: function (on) { if (window.heroPadTalk) window.heroPadTalk(!!on); }
});
