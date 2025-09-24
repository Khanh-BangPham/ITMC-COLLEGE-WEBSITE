// Student Layout JavaScript
$(document).ready(function() {
    // Sidebar toggle functionality
    $('#sidebarToggle').on('click', function() {
        toggleSidebar();
    });

    // Overlay click to close sidebar
    $('#sidebarOverlay').on('click', function() {
        closeSidebar();
    });

    // Close sidebar on escape key
    $(document).on('keydown', function(e) {
        if (e.key === 'Escape') {
            closeSidebar();
        }
    });

    // Set active navigation item
    setActiveNavItem();

    // Initialize tooltips
    var tooltipTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="tooltip"]'));
    var tooltipList = tooltipTriggerList.map(function (tooltipTriggerEl) {
        return new bootstrap.Tooltip(tooltipTriggerEl);
    });

    // Search functionality
    $('.search-box input').on('input', function() {
        const query = $(this).val().toLowerCase();
        if (query.length > 2) {
            performSearch(query);
        }
    });

    // Auto-hide alerts after 5 seconds
    $('.alert').each(function() {
        var alert = $(this);
        setTimeout(function() {
            alert.fadeOut('slow');
        }, 5000);
    });

    // Handle dropdown toggle state
    $('.sidebar-nav .dropdown-toggle').on('click', function(e) {
        e.preventDefault();
        var target = $(this).attr('href');
        var collapse = new bootstrap.Collapse(document.querySelector(target), {
            toggle: true
        });
    });

    // Persist sidebar state
    if (localStorage.getItem('studentSidebarCollapsed') === 'true') {
        $('#studentSidebar').addClass('collapsed');
        $('.student-main').addClass('full-width');
    }

    // Window resize handler
    $(window).on('resize', function() {
        handleResize();
    });

    // Initial resize check
    handleResize();

    // Initialize progress animations
    animateProgressBars();

    // Load notifications
    loadNotifications();

    // Set up periodic updates
    setInterval(loadNotifications, 300000); // Every 5 minutes
});

function toggleSidebar() {
    const sidebar = $('#studentSidebar');
    const main = $('.student-main');
    const overlay = $('#sidebarOverlay');

    if (window.innerWidth <= 991.98) {
        // Mobile behavior
        sidebar.toggleClass('show');
        overlay.toggleClass('show');
    } else {
        // Desktop behavior
        sidebar.toggleClass('collapsed');
        main.toggleClass('full-width');

        // Save state
        localStorage.setItem('studentSidebarCollapsed', sidebar.hasClass('collapsed'));
    }
}

function closeSidebar() {
    const sidebar = $('#studentSidebar');
    const overlay = $('#sidebarOverlay');

    if (window.innerWidth <= 991.98) {
        sidebar.removeClass('show');
        overlay.removeClass('show');
    }
}

function setActiveNavItem() {
    const currentPath = window.location.pathname;

    $('.sidebar-nav .nav-link').each(function() {
        const link = $(this);
        const href = link.attr('href');

        // Remove active class from all links
        link.removeClass('active');

        // Check if current path matches link href
        if (href && currentPath.includes(href)) {
            link.addClass('active');

            // If it's a child menu item, expand parent
            const parentCollapse = link.closest('.collapse');
            if (parentCollapse.length) {
                parentCollapse.addClass('show');
                const parentToggle = $(`[href="#${parentCollapse.attr('id')}"]`);
                parentToggle.attr('aria-expanded', 'true');
            }
        }
    });
}

function handleResize() {
    const sidebar = $('#studentSidebar');
    const overlay = $('#sidebarOverlay');

    if (window.innerWidth > 991.98) {
        // Desktop - hide overlay and mobile classes
        overlay.removeClass('show');
        sidebar.removeClass('show');
    } else {
        // Mobile - reset to closed state
        sidebar.removeClass('collapsed show');
        $('.student-main').removeClass('full-width');
        overlay.removeClass('show');
    }
}

function performSearch(query) {
    // Simulate search functionality - you can replace this with actual AJAX call
    console.log('Searching for:', query);

    // Example search results display
    const searchResults = [
        { title: 'Database Design Course', type: 'course', url: '/Student/Courses/Details/1' },
        { title: 'Web Development Assignment', type: 'assignment', url: '/Student/Assignments/Details/2' },
        { title: 'Programming Fundamentals', type: 'course', url: '/Student/Courses/Details/3' }
    ];

    displaySearchResults(searchResults.filter(item =>
        item.title.toLowerCase().includes(query)
    ));
}

function displaySearchResults(results) {
    // Create search results dropdown (you can customize this)
    let resultsHtml = '<div class="search-results dropdown-menu show">';

    if (results.length > 0) {
        results.forEach(result => {
            resultsHtml += `
                <a class="dropdown-item" href="${result.url}">
                    <i class="fas ${getSearchIcon(result.type)} me-2"></i>
                    ${result.title}
                    <small class="text-muted ms-auto">${result.type}</small>
                </a>
            `;
        });
    } else {
        resultsHtml += '<div class="dropdown-item-text">No results found</div>';
    }

    resultsHtml += '</div>';

    // Remove existing results
    $('.search-results').remove();

    // Add new results
    $('.search-box').append(resultsHtml);
}

function getSearchIcon(type) {
    switch (type) {
        case 'course': return 'fa-book';
        case 'assignment': return 'fa-tasks';
        case 'grade': return 'fa-chart-bar';
        case 'announcement': return 'fa-bullhorn';
        default: return 'fa-file';
    }
}

function animateProgressBars() {
    $('.progress-bar').each(function() {
        const progressBar = $(this);
        const percentage = progressBar.attr('aria-valuenow');

        progressBar.css('width', '0%');

        setTimeout(() => {
            progressBar.animate({
                width: percentage + '%'
            }, 1000);
        }, 500);
    });
}

function loadNotifications() {
    // Simulate loading notifications - replace with actual AJAX call
    const notifications = [
        {
            id: 1,
            title: 'Assignment Due',
            message: 'Database Design project due tomorrow',
            type: 'warning',
            time: '2 hours ago',
            icon: 'fa-calendar'
        },
        {
            id: 2,
            title: 'Grade Posted',
            message: 'Web Development Quiz - 85/100',
            type: 'success',
            time: '1 day ago',
            icon: 'fa-check-circle'
        }
    ];

    updateNotificationBadge(notifications.length);
    updateNotificationDropdown(notifications);
}

function updateNotificationBadge(count) {
    const badge = $('.notification-btn .badge');
    if (count > 0) {
        badge.text(count).show();
    } else {
        badge.hide();
    }
}

function updateNotificationDropdown(notifications) {
    const dropdown = $('.notification-dropdown');
    let notificationHtml = '<li><h6 class="dropdown-header">Notifications</h6></li>';

    if (notifications.length > 0) {
        notifications.forEach(notification => {
            notificationHtml += `
                <li><a class="dropdown-item" href="javascript:void(0)" data-notification-id="${notification.id}">
                    <div class="notification-item">
                        <i class="fas ${notification.icon} text-${getNotificationType(notification.type)}"></i>
                        <div>
                            <strong>${notification.title}</strong>
                            <p>${notification.message}</p>
                            <small>${notification.time}</small>
                        </div>
                    </div>
                </a></li>
            `;
        });
        notificationHtml += '<li><hr class="dropdown-divider"></li>';
        notificationHtml += '<li><a class="dropdown-item text-center" href="/Student/Notifications">View All Notifications</a></li>';
    } else {
        notificationHtml += '<li><div class="dropdown-item-text text-center">No new notifications</div></li>';
    }

    // Update only the notification items, keep the header
    dropdown.html(notificationHtml);
}

function getNotificationType(type) {
    switch (type) {
        case 'success': return 'success';
        case 'warning': return 'warning';
        case 'error': return 'danger';
        default: return 'primary';
    }
}

// Notification functions
function showNotification(message, type = 'info', duration = 5000) {
    const alertClass = getAlertClass(type);
    const alertHtml = `
        <div class="alert ${alertClass} alert-dismissible fade show" role="alert">
            <i class="fas ${getAlertIcon(type)} me-2"></i>
            ${message}
            <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
        </div>
    `;

    $('body').append(`<div class="toast-container position-fixed top-0 end-0 p-3">${alertHtml}</div>`);

    // Auto-hide after duration
    setTimeout(function() {
        $('.toast-container .alert:first').fadeOut('slow', function() {
            $(this).parent().remove();
        });
    }, duration);
}

function getAlertClass(type) {
    switch (type) {
        case 'success': return 'alert-success';
        case 'error': return 'alert-danger';
        case 'warning': return 'alert-warning';
        default: return 'alert-info';
    }
}

function getAlertIcon(type) {
    switch (type) {
        case 'success': return 'fa-check-circle';
        case 'error': return 'fa-exclamation-circle';
        case 'warning': return 'fa-exclamation-triangle';
        default: return 'fa-info-circle';
    }
}

// Grade calculation helpers
function calculateGPA(grades) {
    if (!grades || grades.length === 0) return 0;

    const gradePoints = {
        'A+': 4.0, 'A': 4.0, 'A-': 3.7,
        'B+': 3.3, 'B': 3.0, 'B-': 2.7,
        'C+': 2.3, 'C': 2.0, 'C-': 1.7,
        'D+': 1.3, 'D': 1.0, 'F': 0.0
    };

    let totalPoints = 0;
    let totalCredits = 0;

    grades.forEach(grade => {
        const points = gradePoints[grade.letter] || 0;
        const credits = grade.credits || 3;
        totalPoints += points * credits;
        totalCredits += credits;
    });

    return totalCredits > 0 ? (totalPoints / totalCredits).toFixed(2) : 0;
}

function getGradeColor(grade) {
    if (grade >= 3.5) return 'success';
    if (grade >= 2.5) return 'warning';
    return 'danger';
}

// Assignment status helpers
function getAssignmentStatusClass(status) {
    switch (status.toLowerCase()) {
        case 'submitted': return 'assignment-status submitted';
        case 'graded': return 'assignment-status graded';
        case 'overdue': return 'assignment-status overdue';
        default: return 'assignment-status pending';
    }
}

function formatAssignmentDueDate(dueDate) {
    const due = new Date(dueDate);
    const now = new Date();
    const diffTime = due - now;
    const diffDays = Math.ceil(diffTime / (1000 * 60 * 60 * 24));

    if (diffDays < 0) {
        return `<span class="text-danger">Overdue by ${Math.abs(diffDays)} day(s)</span>`;
    } else if (diffDays === 0) {
        return `<span class="text-warning">Due today</span>`;
    } else if (diffDays === 1) {
        return `<span class="text-info">Due tomorrow</span>`;
    } else {
        return `Due in ${diffDays} day(s)`;
    }
}

// Course progress helpers
function updateCourseProgress(courseId, percentage) {
    const progressBar = $(`#course-${courseId} .progress-bar`);
    progressBar.css('width', percentage + '%');
    progressBar.attr('aria-valuenow', percentage);
    progressBar.text(percentage + '%');
}

// Hide search results when clicking outside
$(document).on('click', function(e) {
    if (!$(e.target).closest('.search-box').length) {
        $('.search-results').remove();
    }
});

// Export functions to global scope for use in other scripts
window.StudentLayout = {
    showNotification,
    calculateGPA,
    getGradeColor,
    getAssignmentStatusClass,
    formatAssignmentDueDate,
    updateCourseProgress,
    loadNotifications
};