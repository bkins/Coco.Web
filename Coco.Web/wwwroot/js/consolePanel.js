window.consolePanel = {
    focusInput: function (element) {
        if (element) {
            setTimeout(() => element.focus(), 50);
        }
    },
    scrollToBottom: function (element) {
        if (element) {
            setTimeout(() => {
                element.scrollTo({ top: element.scrollHeight, behavior: 'smooth' });
            }, 50);
        }
    },

    preventTabDefault: function (element) {
        if (!element) return;
        element.addEventListener("keydown", (e) => {
            if (e.key === "Tab") {
                e.preventDefault();
            }
        });
    }
};


