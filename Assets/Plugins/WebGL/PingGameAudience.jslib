mergeInto(LibraryManager.library, {
  PingGameAudienceSend: function (jsonPtr) {
    try {
      if (typeof BroadcastChannel === 'undefined') return;
      if (!Module.pingGameAudienceChannel) {
        Module.pingGameAudienceChannel = new BroadcastChannel('ping-game-audience');
      }
      Module.pingGameAudienceChannel.postMessage(UTF8ToString(jsonPtr));
    } catch (error) {
      try {
        if (Module.pingGameAudienceChannel) Module.pingGameAudienceChannel.close();
      } catch (closeError) { }
      Module.pingGameAudienceChannel = null;
    }
  }
});