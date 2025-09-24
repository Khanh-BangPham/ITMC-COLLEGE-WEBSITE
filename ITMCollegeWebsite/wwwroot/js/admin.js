// Admin Layout JavaScript
$(document).ready(function() {
    // Sidebar toggle functionality
    $('#sidebarToggle, #mobileSidebarToggle').on('click', function() {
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

    // Initialize popovers
    var popoverTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="popover"]'));
    var popoverList = popoverTriggerList.map(function (popoverTriggerEl) {
        return new bootstrap.Popover(popoverTriggerEl);
    });

    // Smooth scrolling for anchor links
    $('a[href^="#"]').on('click', function(e) {
        var target = $(this.getAttribute('href'));
        if (target.length) {
            e.preventDefault();
            $('html, body').stop().animate({
                scrollTop: target.offset().top - 100
            }, 1000);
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
    if (localStorage.getItem('adminSidebarCollapsed') === 'true') {
        $('#adminSidebar').addClass('collapsed');
        $('.admin-main').addClass('full-width');
    }

    // Window resize handler
    $(window).on('resize', function() {
        handleResize();
    });

    // Initial resize check
    handleResize();
});

function toggleSidebar() {
    const sidebar = $('#adminSidebar');
    const main = $('.admin-main');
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
        localStorage.setItem('adminSidebarCollapsed', sidebar.hasClass('collapsed'));
    }
}

function closeSidebar() {
    const sidebar = $('#adminSidebar');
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
    const sidebar = $('#adminSidebar');
    const overlay = $('#sidebarOverlay');

    if (window.innerWidth > 991.98) {
        // Desktop - hide overlay and mobile classes
        overlay.removeClass('show');
        sidebar.removeClass('show');
    } else {
        // Mobile - reset to closed state
        sidebar.removeClass('collapsed show');
        $('.admin-main').removeClass('full-width');
        overlay.removeClass('show');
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

    $('#toast-container').append(alertHtml);

    // Auto-hide after duration
    setTimeout(function() {
        $('#toast-container .alert:first').fadeOut('slow', function() {
            $(this).remove();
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

// Data table initialization
function initializeDataTable(tableId, options = {}) {
    const defaultOptions = {
        responsive: true,
        pageLength: 25,
        lengthMenu: [[10, 25, 50, 100, -1], [10, 25, 50, 100, "All"]],
        dom: '<"row"<"col-sm-12 col-md-6"l><"col-sm-12 col-md-6"f>>' +
             '<"row"<"col-sm-12"tr>>' +
             '<"row"<"col-sm-12 col-md-5"i><"col-sm-12 col-md-7"p>>',
        language: {
            search: "_INPUT_",
            searchPlaceholder: "Search records...",
            lengthMenu: "Show _MENU_ entries",
            info: "Showing _START_ to _END_ of _TOTAL_ entries",
            infoEmpty: "No entries available",
            infoFiltered: "(filtered from _MAX_ total entries)",
            paginate: {
                first: "First",
                last: "Last",
                next: "Next",
                previous: "Previous"
            }
        }
    };

    const finalOptions = { ...defaultOptions, ...options };
    return $(`#${tableId}`).DataTable(finalOptions);
}

// Form validation helpers
function validateForm(formId) {
    const form = document.getElementById(formId);
    if (!form) return false;

    return form.checkValidity();
}

function highlightFormErrors(formId) {
    const form = $(`#${formId}`);
    form.find('.form-control').each(function() {
        const input = $(this);
        if (!input[0].checkValidity()) {
            input.addClass('is-invalid');
        } else {
            input.removeClass('is-invalid').addClass('is-valid');
        }
    });
}

// AJAX helpers
function makeAjaxRequest(url, method = 'GET', data = null, successCallback = null, errorCallback = null) {
    const options = {
        url: url,
        method: method,
        headers: {
            'X-Requested-With': 'XMLHttpRequest'
        }
    };

    if (method !== 'GET' && data) {
        options.data = data;
        options.contentType = 'application/json';
        if (typeof data === 'object') {
            options.data = JSON.stringify(data);
        }
    }

    $.ajax(options)
        .done(function(response) {
            if (successCallback) {
                successCallback(response);
            }
        })
        .fail(function(xhr, status, error) {
            if (errorCallback) {
                errorCallback(xhr, status, error);
            } else {
                showNotification('An error occurred: ' + error, 'error');
            }
        });
}

// Modal helpers
function showModal(modalId, options = {}) {
    const modal = new bootstrap.Modal(document.getElementById(modalId), options);
    modal.show();
    return modal;
}

function hideModal(modalId) {
    const modalElement = document.getElementById(modalId);
    const modal = bootstrap.Modal.getInstance(modalElement);
    if (modal) {
        modal.hide();
    }
}

// Loading states
function showLoading(elementId) {
    const element = $(`#${elementId}`);
    element.prop('disabled', true);
    const originalText = element.text();
    element.data('original-text', originalText);
    element.html('<i class="fas fa-spinner fa-spin me-2"></i>Loading...');
}

function hideLoading(elementId) {
    const element = $(`#${elementId}`);
    element.prop('disabled', false);
    const originalText = element.data('original-text');
    if (originalText) {
        element.text(originalText);
    }
}

// Export functions to global scope for use in other scripts
window.AdminLayout = {
    showNotification,
    initializeDataTable,
    validateForm,
    highlightFormErrors,
    makeAjaxRequest,
    showModal,
    hideModal,
    showLoading,
    hideLoading
};