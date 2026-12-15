mergeInto(LibraryManager.library, {
  // Listens for the Swip feed's messages and forwards them to the SwipBridge game object.
  SwipInit: function (goPtr) {
    var go = UTF8ToString(goPtr);
    window.addEventListener("message", function (e) {
      var d = e.data;
      if (!d || typeof d !== "object" || !window.unityInstance) return;
      if (d.type === "SWIP_STATE_CHANGE")
        window.unityInstance.SendMessage(go, d.isActive ? "OnSwipResume" : "OnSwipPause");
      else if (d.type === "SWIP_RESTART")
        window.unityInstance.SendMessage(go, "OnSwipRestart");
    });
  },
  // Tells the Swip feed (the parent page) about the game: started, score, game over.
  SwipPost: function (typePtr, score) {
    try { window.parent.postMessage({ type: UTF8ToString(typePtr), score: score }, "*"); } catch (e) {}
  }
});
