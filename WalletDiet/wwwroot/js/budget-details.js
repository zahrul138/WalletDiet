
document.addEventListener("DOMContentLoaded", function () {

    // =========================================
    // PAGE ENTRANCE ANIMATION
    // =========================================

    const animatedElements = document.querySelectorAll(
        ".review-header, .review-period, .summary-card, " +
        ".final-balance-card, .review-section"
    );

    animatedElements.forEach(function (element, index) {

        element.classList.add("review-animate");

        element.style.animationDelay = `${index * 0.12}s`;

    });


    // =========================================
    // EXPENSE PROGRESS BAR ANIMATION
    // =========================================

    const progressBars = document.querySelectorAll(
        ".category-progress-fill"
    );

    progressBars.forEach(function (bar) {

        const targetWidth = bar.style.width;

        bar.style.width = "0%";

        requestAnimationFrame(function () {

            requestAnimationFrame(function () {

                bar.style.width = targetWidth;

            });

        });

    });


    console.log("BudgetDetails JavaScript initialized.");

});
