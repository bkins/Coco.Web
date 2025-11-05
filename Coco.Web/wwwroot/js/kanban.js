window.kanbanInterop = {
    setDotNetHelper: function (dotnetHelper) {
        window.kanbanInterop.helper = dotnetHelper;
        console.log("✅ DotNet helper registered");
    },

    onCardClick: function (storyId) {
        if (window.kanbanInterop.helper) {
            console.log("📨 Sending storyId to .NET:", storyId);
            window.kanbanInterop.helper.invokeMethodAsync("ShowStoryFromJs", storyId);
        } else {
            console.error("🚨 kanbanInterop.helper is not set yet");
        }
    }
};
