// ブラウザ版で、成績カードの画像をダウンロードさせる
mergeInto(LibraryManager.library, {
  PingGameDownload: function (namePtr, dataPtr, length) {
    var name = UTF8ToString(namePtr);
    var bytes = HEAPU8.slice(dataPtr, dataPtr + length);
    var url = URL.createObjectURL(new Blob([bytes], { type: 'image/png' }));
    var link = document.createElement('a');
    link.href = url;
    link.download = name;
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
    setTimeout(function () { URL.revokeObjectURL(url); }, 10000);
  }
});
