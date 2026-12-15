// stamp: the edition and license line (LicenseStatusResponse.PrintStamp), printed at the foot of the page.
window.blPrint = (elementId, stamp) => {
    const el = document.getElementById(elementId);
    if (!el) return;

    const escape = (text) => String(text || '')
        .replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');

    const printWindow = window.open('', '_blank', 'width=900,height=1000');
    printWindow.document.write(`
        <html>
        <head>
            <title>Bill of Lading</title>
            <style>
                body { font-family: Georgia, serif; padding: 32px; color: #1a1a1a; }
                .mud-divider { border: none; border-top: 1px solid #ddd; margin: 16px 0; }
                .marilog-stamp { position: fixed; bottom: 6px; left: 0; right: 0; text-align: center;
                                 font-family: Arial, sans-serif; font-size: 8px; color: #8a8a8a; }
            </style>
        </head>
        <body>${el.innerHTML}<div class="marilog-stamp">${escape(stamp)}</div></body>
        </html>
    `);
    printWindow.document.close();
    printWindow.focus();
    setTimeout(() => {
        printWindow.print();
        printWindow.close();
    }, 300);
};

window.blDownloadFile = (fileName, contentType, byteArray) => {
    const blob = new Blob([new Uint8Array(byteArray)], { type: contentType });
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName;
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
    URL.revokeObjectURL(url);
};