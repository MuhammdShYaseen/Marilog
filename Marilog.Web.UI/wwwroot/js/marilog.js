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