function addContent(url, clickedButton) {
    // Load page into iframe
    const frame = document.getElementById("content-frame");

    if (!frame) {
        console.error("Content iframe not found!");
        return;
    }

    if (!url) {
        console.error("No page URL provided!");
        return;
    }

    // Load the requested MVC page
    frame.src = url;

    // Update active sidebar button
    document.querySelectorAll(".nav-item")
        .forEach(btn => btn.classList.remove("active"));

    if (clickedButton) {
        clickedButton.classList.add("active");
    }
}


document.addEventListener("DOMContentLoaded", function () {
    const greetingElement = document.getElementById("dashboard-greeting");

    if (!greetingElement) {
        return;
    }

    const hour = new Date().getHours();
    let greeting;

    if (hour < 12) {
        greeting = "Good morning";
    } else if (hour < 17) {
        greeting = "Good afternoon";
    } else {
        greeting = "Good evening";
    }

    const Name = sessionStorage.getItem("Name");

    greetingElement.textContent = Name
        ? greeting + ", " + Name + " 👋"
        : greeting + " 👋";
});
