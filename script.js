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


document.addEventListener("DOMContentLoaded", function () {
    const searchInput = document.getElementById("project-search");

    if (!searchInput) return;

    const projects = document.querySelectorAll(".project[data-project]");

    searchInput.addEventListener("input", function () {
        const searchText = searchInput.value.toLowerCase().trim();

        projects.forEach(function (project) {
            const projectText = project.textContent.toLowerCase();

            project.hidden = !projectText.includes(searchText);
        });
    });
});



document.addEventListener("DOMContentLoaded", function () {
    const form = document.getElementById("register-form");

    if (!form) return;

    form.addEventListener("submit", function (event) {
        event.preventDefault();

        const password = document.getElementById("password");
        const confirmPassword = document.getElementById("confirm-password");
        if (!password || !confirmPassword) {
            console.error("Password fields not found.");
            return;
        }

        if (password.value !== confirmPassword.value) {
            alert("Passwords do not match!");
            return;
        }

        alert("Registration form validated successfully!");
    });
});

