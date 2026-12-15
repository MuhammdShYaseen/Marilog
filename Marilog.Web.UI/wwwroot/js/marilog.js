window.marilogDownload = {
    downloadBytes: function (fileName, contentType, bytes) {
        // bytes arrives from Blazor as a Base64 string
        const byteCharacters = atob(bytes);
        const byteNumbers = new Array(byteCharacters.length);
        for (let i = 0; i < byteCharacters.length; i++) {
            byteNumbers[i] = byteCharacters.charCodeAt(i);
        }
        const byteArray = new Uint8Array(byteNumbers);
        const blob = new Blob([byteArray], { type: contentType });
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = fileName;
        document.body.appendChild(a);
        a.click();
        document.body.removeChild(a);
        URL.revokeObjectURL(url);
    }
};

window.downloadFile = (fileName, contentType, bytes) => {
    const blob = new Blob(
        [bytes],
        { type: contentType }
    );

    const url = URL.createObjectURL(blob);

    const anchor = document.createElement("a");

    anchor.href = url;
    anchor.download = fileName;

    document.body.appendChild(anchor);
    anchor.click();
    anchor.remove();

    URL.revokeObjectURL(url);
};

// Back button on details pages: go to the previous page; false when there is none (page opened directly).
window.marilogGoBack = () => {
    if (window.history.length > 1) { window.history.back(); return true; }
    return false;
};

// Marilog Personal: the desktop window has no Windows frame (Marilog.Personal, MainWindow + WindowFrame).
// Any free spot of the app bar (or the sign-in page's top bar, .marilog-drag) moves the window,
// the edges resize it, the window buttons (data-window) minimize / maximize / close it —
// each one a message to the program (MainWindow.OnWebMessage).
// window.chrome.webview exists only inside WebView2: in a browser none of this runs.
(function () {
    var host = window.chrome && window.chrome.webview;
    if (!host) return;

    // Shows the window buttons and the sign-in title bar (css/app.css).
    document.documentElement.classList.add('marilog-desktop');

    // Resize edges, outside #app so Blazor never removes them; hidden when maximized (css/app.css).
    ['t', 'b', 'l', 'r', 'tl', 'tr', 'bl', 'br'].forEach(function (edge) {
        var div = document.createElement('div');
        div.className = 'marilog-edge';
        div.setAttribute('data-edge', edge);
        document.body.appendChild(div);
    });

    // The mouse-down starts Windows' own move / resize, so the page never sees the mouse-up
    // and never gets a double-click: a second press within 400 ms counts as one.
    var lastDown = 0;

    document.addEventListener('mousedown', function (e) {
        if (e.button !== 0 || !e.target.closest) return;

        var edge = e.target.closest('.marilog-edge');
        if (edge) {
            e.preventDefault();
            host.postMessage('resize:' + edge.getAttribute('data-edge'));
            return;
        }

        // Buttons, links, inputs and menus in the bar keep working; everything else in it moves the window.
        var bar = e.target.closest('.mud-appbar, .marilog-drag');
        if (!bar || e.target.closest('button, a, input, .mud-menu')) return;

        e.preventDefault();
        var now = Date.now();
        if (now - lastDown < 400) {
            lastDown = 0;
            host.postMessage('maximize');
        } else {
            lastDown = now;
            host.postMessage('drag');
        }
    });

    // Window buttons act on click (as in Windows: press, move away, release = nothing).
    document.addEventListener('click', function (e) {
        var button = e.target.closest && e.target.closest('[data-window]');
        if (button) host.postMessage(button.getAttribute('data-window'));
    });
})();