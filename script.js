function addContent(fileName, clickedButton){
    // Load page into iframe
    document.getElementById("content-frame").src = fileName;

    // Remove active state from all buttons
    document.querySelectorAll(".sidebar button")
        .forEach(btn => btn.classList.remove("active"));

    // Add active state to clicked button
    clickedButton.classList.add("active");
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


document.addEventListener("DOMContentLoaded", function () {
    const nameElement = document.getElementById("display-name");

    if (!nameElement) {
        return;
    }

    const Name = sessionStorage.getItem("Name");

    nameElement.textContent = Name
        ? Name + " · Freelancer"
        : "Freelancer";
});
