
window.addEventListener("load", () => {
    const loadingScreen = document.getElementById("loadingScreen");

    if (loadingScreen) {
        setTimeout(() => {
            loadingScreen.classList.add("hide");

            setTimeout(() => {
                loadingScreen.remove();
            }, 400);
        }, 1500);
    }
});
