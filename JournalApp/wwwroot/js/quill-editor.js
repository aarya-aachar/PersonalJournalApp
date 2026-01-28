var quill;
var dotnetRef;

window.initializeQuill = function (editorId, dotnetHelper) {
    dotnetRef = dotnetHelper;

    quill = new Quill('#' + editorId, {
        theme: 'snow',
        modules: {
            toolbar: [
                [{ header: [1, 2, 3, false] }],
                ['bold', 'italic', 'underline'],
                [{ list: 'ordered' }, { list: 'bullet' }],
                ['link'],
                ['clean']
            ]
        }
    });

    // Listen for text changes and notify Blazor
    quill.on('text-change', function () {
        if (dotnetRef) {
            dotnetRef.invokeMethodAsync('UpdateContentFromQuill', quill.root.innerHTML);
        }
    });
};

window.getQuillContent = function () {
    return quill.root.innerHTML;
};

window.setQuillContent = function (html) {
    quill.root.innerHTML = html;
};
