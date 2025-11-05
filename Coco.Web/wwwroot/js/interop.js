// This function resizes a textarea to fit its content.
window.autoGrow = (element) => {
    if (element) {
        element.style.height = 'auto'; // Reset the height
        element.style.height = (element.scrollHeight) + 'px'; // Set height to match content
    }
};

// This function resets a textarea to its minimum/default height
window.resetTextareaHeight = (element) => {
    if (element) {
        element.style.height = 'auto'; // Reset to default
        // Or set to a specific minimum height if you prefer:
        // element.style.height = '60px'; 
    }
};