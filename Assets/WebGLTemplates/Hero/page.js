(function () {
  "use strict";
  var canvas = document.getElementById("game"), cover = document.getElementById("cover"), start = document.getElementById("start");
  var status = document.getElementById("status"), bar = document.getElementById("bar"), pad = document.getElementById("pad");
  // A laptop with a touch screen keeps its keyboard layout until the screen is actually touched.
  var phone = matchMedia("(pointer: coarse)").matches;

  function fail(message) {
    bar.hidden = true; start.hidden = false; start.textContent = "다시 시도";
    start.onclick = function () { location.reload(); };
    status.textContent = message;
  }

  // ---- Touch pad: sends the same key events as a keyboard -------------------------------
  var codes = {
    ArrowLeft: ["ArrowLeft", 37], ArrowUp: ["ArrowUp", 38], ArrowRight: ["ArrowRight", 39], ArrowDown: ["ArrowDown", 40],
    KeyJ: ["j", 74], KeyK: ["k", 75], KeyX: ["x", 88], KeyQ: ["q", 81], KeyE: ["e", 69], KeyH: ["h", 72], KeyT: ["t", 84], Tab: ["Tab", 9]
  };
  var held = {};
  function key(code, down) {
    if (!!held[code] === down) return;
    held[code] = down;
    canvas.dispatchEvent(new KeyboardEvent(down ? "keydown" : "keyup", {
      code: code, key: codes[code][0], keyCode: codes[code][1], which: codes[code][1], bubbles: true, cancelable: true
    }));
  }
  // Unity samples keys once a frame. Hold a quick tap long enough to be seen at 30 fps.
  var pressedAt = {};
  function press(button) { var c = button.dataset.key; pressedAt[c] = performance.now(); button.classList.add("on"); key(c, true); }
  function release(button) {
    var c = button.dataset.key, at = pressedAt[c];
    button.classList.remove("on");
    setTimeout(function () { if (pressedAt[c] === at) key(c, false); }, Math.max(0, 50 - (performance.now() - at)));
  }
  pad.querySelectorAll("button").forEach(function (button) {
    button.tabIndex = -1;
    button.addEventListener("pointerdown", function (e) { e.preventDefault(); button.setPointerCapture(e.pointerId); press(button); });
    ["pointerup", "pointercancel", "lostpointercapture"].forEach(function (type) {
      button.addEventListener(type, function () { if (button.classList.contains("on")) release(button); });
    });
  });

  var stick = document.getElementById("stick"), finger = null, origin = null;
  function steer(dx, dy) {
    var far = Math.hypot(dx, dy) > 14, a = Math.atan2(dy, dx) / (Math.PI / 8);
    // Eight equal sectors, so a slightly crooked thumb still walks straight.
    function near(center) { var d = Math.abs(a - center); return far && Math.min(d, 16 - d) < 3; }
    var on = { ArrowRight: near(0), ArrowDown: near(4), ArrowLeft: near(8), ArrowUp: near(-4) };
    Object.keys(on).forEach(function (code) { key(code, on[code]); stick.classList.toggle(code, on[code]); });
  }
  function place(dx, dy) {
    var most = 44, n = Math.max(1, Math.hypot(dx, dy) / most);
    stick.style.setProperty("--dx", dx / n + "px"); stick.style.setProperty("--dy", dy / n + "px");
  }
  stick.addEventListener("pointerdown", function (e) {
    if (finger !== null) return;
    e.preventDefault(); finger = e.pointerId; stick.setPointerCapture(finger);
    var box = stick.getBoundingClientRect();
    origin = [e.clientX, e.clientY];
    stick.style.setProperty("--x", e.clientX - box.left + "px"); stick.style.setProperty("--y", e.clientY - box.top + "px");
  });
  stick.addEventListener("pointermove", function (e) {
    if (e.pointerId !== finger) return;
    var dx = e.clientX - origin[0], dy = e.clientY - origin[1];
    steer(dx, dy); place(dx, dy);
  });
  function letGo(e) {
    if (e && e.pointerId !== finger) return;
    finger = null; steer(0, 0); place(0, 0);
    stick.style.removeProperty("--x"); stick.style.removeProperty("--y");
  }
  ["pointerup", "pointercancel", "lostpointercapture"].forEach(function (type) { stick.addEventListener(type, letGo); });

  function releaseAll() {
    letGo();
    Object.keys(held).forEach(function (c) { key(c, false); });
    pad.querySelectorAll(".on").forEach(function (b) { b.classList.remove("on"); });
  }
  addEventListener("blur", releaseAll);
  document.addEventListener("visibilitychange", function () { if (document.hidden) releaseAll(); });
  addEventListener("contextmenu", function (e) { e.preventDefault(); });
  // iOS Safari ignores touch-action for pinch and double-tap zoom.
  addEventListener("gesturestart", function (e) { e.preventDefault(); });
  var playing = false;
  addEventListener("pointerdown", function (e) { if (playing && e.pointerType === "touch") pad.hidden = false; }, true);
  addEventListener("keydown", function (e) { if (playing && e.isTrusted) pad.hidden = true; }, true);

  // ---- Map placement, called from HeroShare.jslib every frame ---------------------------
  // The notch at the right edge as a share of the width, or -1 while the pad is hidden.
  var notch = 0, probe = document.getElementById("notch");
  function measure() { if (!pad.hidden) notch = probe.offsetWidth / innerWidth; }
  addEventListener("resize", measure);
  new MutationObserver(measure).observe(pad, { attributes: true, attributeFilter: ["hidden"] });
  window.heroPadInset = function () { return pad.hidden ? -1 : notch; };
  // During a conversation style.css hides everything but the two answer buttons.
  window.heroPadTextEnd = function () { return pad.hidden ? -1 : pad.querySelector(".hit").offsetLeft / innerWidth; };
  window.heroPadTalk = function (on) {
    pad.classList.toggle("talk", on);
    if (!on) return;
    letGo();
    pad.querySelectorAll("button.on:not(.hit):not(.roll)").forEach(release);
  };

  // ---- Sharing, called from HeroShare.jslib ---------------------------------------------
  window.heroShare = function (text) {
    var url = location.origin + location.pathname;
    function copy() { if (navigator.clipboard) navigator.clipboard.writeText(text + "\n" + url).catch(function () {}); }
    if (phone && navigator.share) navigator.share({ text: text, url: url }).catch(function (e) { if (e.name !== "AbortError") copy(); });
    else copy();
  };

  // ---- Loading and start ----------------------------------------------------------------
  function begin() {
    if (playing) return;
    playing = true;
    document.body.classList.add("playing");
    cover.hidden = true;
    pad.hidden = !phone;
    if (phone && document.documentElement.requestFullscreen) {
      document.documentElement.requestFullscreen({ navigationUI: "hide" })
        .then(function () { return screen.orientation && screen.orientation.lock && screen.orientation.lock("landscape"); })
        .catch(function () {});
    }
    canvas.focus();
  }

  if (!document.createElement("canvas").getContext("webgl2")) {
    fail("이 브라우저에서는 게임을 실행할 수 없습니다. 최신 Chrome, Edge, Safari에서 열어 주세요.");
    return;
  }
  var config = HERO.config;
  // Pixel art gains nothing above 2x, and phones at 3x pay for it in frame rate.
  config.devicePixelRatio = Math.min(window.devicePixelRatio || 1, 2);
  config.showBanner = function (message, type) { if (type === "error") { console.error(message); if (!playing) fail("게임을 불러오지 못했습니다. 인터넷 연결을 확인하고 다시 시도해 주세요."); } };

  var script = document.createElement("script");
  script.src = HERO.loader;
  script.onerror = function () { fail("게임을 불러오지 못했습니다. 인터넷 연결을 확인하고 다시 시도해 주세요."); };
  script.onload = function () {
    createUnityInstance(canvas, config, function (p) {
      var n = Math.round(p * 100);
      bar.firstElementChild.style.width = n + "%"; bar.setAttribute("aria-valuenow", n);
      status.textContent = n < 90 ? "불러오는 중 " + n + "%" : "게임을 준비하는 중";
    }).then(function (instance) {
      window.heroGame = instance;
      bar.hidden = true; start.hidden = false; status.textContent = "";
      start.onclick = begin; start.focus();
    }).catch(function (error) {
      console.error(error);
      fail("게임을 시작하지 못했습니다. 다른 탭을 닫고 다시 시도해 주세요.");
    });
  };
  document.body.appendChild(script);
})();
