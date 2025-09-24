// ITM College Website - Modern JavaScript
'use strict';

// ============ Global Variables ============
let isScrolled = false;
let ticking = false;

// ============ DOM Ready ============
document.addEventListener('DOMContentLoaded', function() {
    initializeApp();
});

// ============ App Initialization ============
function initializeApp() {
    initNavbar();
    initScrollEffects();
    initAnimations();
    initTooltips();
    initModals();
    initForms();
    initCounters();
    initParallax();
    initLazyLoading();
    initBackToTop();
    initSmoothScroll();
    initThemeToggle();
    initLogoutConfirmation();
    initAdminSidebar();
}

// ============ Navigation Effects ============
function initNavbar() {
    const navbar = document.querySelector('.navbar-custom');
    const navbarToggler = document.querySelector('.navbar-toggler');
    const navbarCollapse = document.querySelector('.navbar-collapse');

    // Scroll effect
    window.addEventListener('scroll', function() {
        if (!ticking) {
            requestAnimationFrame(function() {
                const scrollTop = window.pageYOffset || document.documentElement.scrollTop;
                
                if (scrollTop > 50 && !isScrolled) {
                    navbar.classList.add('scrolled');
                    isScrolled = true;
                } else if (scrollTop <= 50 && isScrolled) {
                    navbar.classList.remove('scrolled');
                    isScrolled = false;
                }
                ticking = false;
            });
            ticking = true;
        }
    });

    // Mobile menu close on link click
    if (navbarCollapse) {
        navbarCollapse.addEventListener('click', function(e) {
            if (e.target.classList.contains('nav-link')) {
                const bsCollapse = new bootstrap.Collapse(navbarCollapse, {
                    toggle: false
                });
                bsCollapse.hide();
            }
        });
    }

    // Active link highlighting
    highlightActiveNavLink();
}

function highlightActiveNavLink() {
    const currentPath = window.location.pathname;
    const navLinks = document.querySelectorAll('.navbar-nav .nav-link');
    
    navLinks.forEach(link => {
        const linkPath = new URL(link.href).pathname;
        if (currentPath === linkPath || (currentPath !== '/' && linkPath.includes(currentPath))) {
            link.classList.add('active');
        } else {
            link.classList.remove('active');
        }
    });
}

// ============ Scroll Effects ============
function initScrollEffects() {
    const observerOptions = {
        threshold: 0.1,
        rootMargin: '0px 0px -50px 0px'
    };

    const observer = new IntersectionObserver(function(entries) {
        entries.forEach(entry => {
            if (entry.isIntersecting) {
                entry.target.classList.add('animate');
            }
        });
    }, observerOptions);

    // Observe elements for animations
    const animatedElements = document.querySelectorAll('.fade-in-up, .fade-in-left, .fade-in-right, .card-custom, .course-card');
    animatedElements.forEach(el => observer.observe(el));
}

// ============ Animations ============
function initAnimations() {
    // Add CSS classes for animation
    const style = document.createElement('style');
    style.textContent = `
        .fade-in-up:not(.animate) { opacity: 0; transform: translateY(30px); }
        .fade-in-left:not(.animate) { opacity: 0; transform: translateX(-30px); }
        .fade-in-right:not(.animate) { opacity: 0; transform: translateX(30px); }
        .card-custom:not(.animate) { opacity: 0; transform: translateY(20px); }
        .course-card:not(.animate) { opacity: 0; transform: translateY(20px); }
        
        .animate { 
            opacity: 1; 
            transform: translate(0, 0); 
            transition: all 0.6s cubic-bezier(0.175, 0.885, 0.32, 1.275);
        }
    `;
    document.head.appendChild(style);
}

// ============ Bootstrap Components ============
function initTooltips() {
    const tooltipTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="tooltip"]'));
    tooltipTriggerList.map(function(tooltipTriggerEl) {
        return new bootstrap.Tooltip(tooltipTriggerEl);
    });
}

function initModals() {
    const modalTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="modal"]'));
    modalTriggerList.map(function(modalTriggerEl) {
        return new bootstrap.Modal(modalTriggerEl);
    });
}

// ============ Form Enhancements ============
function initForms() {
    // Only apply to forms with 'needs-validation' class (excluding jQuery validation forms)
    const forms = document.querySelectorAll('.needs-validation:not([data-jquery-validate])');
    Array.from(forms).forEach(function(form) {
        form.addEventListener('submit', function(event) {
            if (!form.checkValidity()) {
                event.preventDefault();
                event.stopPropagation();
                
                // Focus first invalid field
                const firstInvalid = form.querySelector(':invalid');
                if (firstInvalid) {
                    firstInvalid.focus();
                    firstInvalid.scrollIntoView({ behavior: 'smooth', block: 'center' });
                }
            }
            form.classList.add('was-validated');
        }, false);
    });

    // Real-time validation only for non-jQuery validation forms
    const inputs = document.querySelectorAll('.needs-validation:not([data-jquery-validate]) input[required], .needs-validation:not([data-jquery-validate]) select[required], .needs-validation:not([data-jquery-validate]) textarea[required]');
    inputs.forEach(input => {
        input.addEventListener('blur', function() {
            validateField(this);
        });
        
        input.addEventListener('input', function() {
            if (this.classList.contains('is-invalid')) {
                validateField(this);
            }
        });
    });
}

function validateField(field) {
    const isValid = field.checkValidity();
    const feedback = field.parentNode.querySelector('.invalid-feedback');
    
    if (isValid) {
        field.classList.remove('is-invalid');
        field.classList.add('is-valid');
    } else {
        field.classList.remove('is-valid');
        field.classList.add('is-invalid');
        
        if (feedback) {
            feedback.textContent = field.validationMessage;
        }
    }
}

// ============ Counter Animation ============
function initCounters() {
    const counters = document.querySelectorAll('.stat-number, .hero-stat-number');
    const counterObserver = new IntersectionObserver(function(entries) {
        entries.forEach(entry => {
            if (entry.isIntersecting) {
                animateCounter(entry.target);
                counterObserver.unobserve(entry.target);
            }
        });
    }, { threshold: 0.5 });

    counters.forEach(counter => counterObserver.observe(counter));
}

function animateCounter(element) {
    const target = parseInt(element.textContent.replace(/\D/g, ''));
    const duration = 2000;
    const step = target / (duration / 16);
    let current = 0;

    const timer = setInterval(function() {
        current += step;
        if (current >= target) {
            current = target;
            clearInterval(timer);
        }
        element.textContent = Math.floor(current).toLocaleString();
    }, 16);
}

// ============ Parallax Effects ============
function initParallax() {
    const parallaxElements = document.querySelectorAll('.hero-section');
    
    if (parallaxElements.length > 0) {
        window.addEventListener('scroll', function() {
            if (!ticking) {
                requestAnimationFrame(function() {
                    const scrolled = window.pageYOffset;
                    parallaxElements.forEach(element => {
                        const rate = scrolled * -0.5;
                        element.style.transform = `translateY(${rate}px)`;
                    });
                    ticking = false;
                });
                ticking = true;
            }
        });
    }
}

// ============ Lazy Loading ============
function initLazyLoading() {
    if ('IntersectionObserver' in window) {
        const imageObserver = new IntersectionObserver(function(entries) {
            entries.forEach(entry => {
                if (entry.isIntersecting) {
                    const img = entry.target;
                    img.src = img.dataset.src;
                    img.classList.remove('lazy');
                    imageObserver.unobserve(img);
                }
            });
        });

        const lazyImages = document.querySelectorAll('img[data-src]');
        lazyImages.forEach(img => imageObserver.observe(img));
    }
}

// ============ Back to Top ============
function initBackToTop() {
    const backToTopButton = document.getElementById('backToTop');
    
    if (backToTopButton) {
        window.addEventListener('scroll', function() {
            if (window.pageYOffset > 300) {
                backToTopButton.style.display = 'block';
                backToTopButton.style.opacity = '1';
            } else {
                backToTopButton.style.opacity = '0';
                setTimeout(() => {
                    if (backToTopButton.style.opacity === '0') {
                        backToTopButton.style.display = 'none';
                    }
                }, 300);
            }
        });

        backToTopButton.addEventListener('click', function() {
            window.scrollTo({
                top: 0,
                behavior: 'smooth'
            });
        });
    }
}

// ============ Smooth Scroll ============
function initSmoothScroll() {
    const smoothScrollLinks = document.querySelectorAll('a[href^="#"]');
    
    smoothScrollLinks.forEach(link => {
        link.addEventListener('click', function(e) {
            const targetId = this.getAttribute('href');
            if (targetId === '#') return;
            
            const targetElement = document.querySelector(targetId);
            if (targetElement) {
                e.preventDefault();
                const offsetTop = targetElement.getBoundingClientRect().top + window.pageYOffset - 80;
                
                window.scrollTo({
                    top: offsetTop,
                    behavior: 'smooth'
                });
            }
        });
    });
}

// ============ Theme Toggle ============
function initThemeToggle() {
    const themeToggle = document.querySelector('#themeToggle');
    const prefersDarkScheme = window.matchMedia('(prefers-color-scheme: dark)');
    
    if (themeToggle) {
        themeToggle.addEventListener('click', function() {
            document.body.classList.toggle('dark-theme');
            const isDark = document.body.classList.contains('dark-theme');
            localStorage.setItem('theme', isDark ? 'dark' : 'light');
        });

        // Load saved theme
        const savedTheme = localStorage.getItem('theme');
        if (savedTheme === 'dark' || (!savedTheme && prefersDarkScheme.matches)) {
            document.body.classList.add('dark-theme');
        }
    }
}

// ============ Multi-step Form Class ============
class MultiStepForm {
    constructor(formSelector) {
        this.form = document.querySelector(formSelector);
        if (!this.form) return;
        
        this.steps = this.form.querySelectorAll('.form-step');
        this.stepIndicators = this.form.querySelectorAll('.step');
        this.currentStep = 0;
        this.totalSteps = this.steps.length;
        this.maxReachedStep = 0;
        
        this.init();
    }
    
    init() {
        this.showStep(0);
        this.bindEvents();
        this.updateProgress();
    }
    
    bindEvents() {
        // Next button
        this.form.addEventListener('click', (e) => {
            if (e.target.classList.contains('btn-next')) {
                e.preventDefault();
                if (this.validateCurrentStep()) {
                    this.nextStep();
                }
            }
        });
        
        // Previous button
        this.form.addEventListener('click', (e) => {
            if (e.target.classList.contains('btn-prev')) {
                e.preventDefault();
                this.prevStep();
            }
        });
        
        // Step indicator clicks
        this.stepIndicators.forEach((step, index) => {
            step.addEventListener('click', (e) => {
                e.preventDefault();
                if (index <= this.maxReachedStep) {
                    this.goToStep(index);
                }
            });
        });
    }
    
    showStep(stepIndex) {
        // Hide all steps
        this.steps.forEach(step => step.classList.remove('active'));
        
        // Show current step
        if (this.steps[stepIndex]) {
            this.steps[stepIndex].classList.add('active');
            this.currentStep = stepIndex;
            
            // Update max reached step
            if (stepIndex > this.maxReachedStep) {
                this.maxReachedStep = stepIndex;
            }
            
            this.updateProgress();
            this.updateButtons();
            this.updateStepIndicator();
            
            // Scroll to top of form
            this.form.scrollIntoView({ behavior: 'smooth', block: 'start' });
        }
    }
    
    nextStep() {
        if (this.currentStep < this.totalSteps - 1) {
            this.showStep(this.currentStep + 1);
        }
    }
    
    prevStep() {
        if (this.currentStep > 0) {
            this.showStep(this.currentStep - 1);
        }
    }
    
    goToStep(stepIndex) {
        if (stepIndex >= 0 && stepIndex < this.totalSteps) {
            this.showStep(stepIndex);
        }
    }
    
    updateProgress() {
        const progress = ((this.currentStep + 1) / this.totalSteps) * 100;
        const progressBar = this.form.querySelector('.progress-bar');
        const stepCounter = this.form.querySelector('.step-counter');
        
        if (progressBar) {
            progressBar.style.width = progress + '%';
        }
        
        if (stepCounter) {
            stepCounter.textContent = `Step ${this.currentStep + 1} of ${this.totalSteps}`;
        }
    }
    
    updateButtons() {
        const prevBtn = this.form.querySelector('.btn-prev');
        const nextBtn = this.form.querySelector('.btn-next');
        const submitBtn = this.form.querySelector('.btn-submit');
        
        if (prevBtn) {
            prevBtn.disabled = this.currentStep === 0;
        }
        
        if (nextBtn && submitBtn) {
            if (this.currentStep === this.totalSteps - 1) {
                nextBtn.style.display = 'none';
                submitBtn.style.display = 'inline-flex';
            } else {
                nextBtn.style.display = 'inline-flex';
                submitBtn.style.display = 'none';
            }
        }
    }
    
    updateStepIndicator() {
        this.stepIndicators.forEach((indicator, index) => {
            indicator.classList.remove('active', 'completed');
            
            if (index < this.currentStep) {
                indicator.classList.add('completed');
            } else if (index === this.currentStep) {
                indicator.classList.add('active');
            }
            
            // Enable/disable step clicking
            if (index <= this.maxReachedStep) {
                indicator.style.cursor = 'pointer';
                indicator.style.opacity = '1';
            } else {
                indicator.style.cursor = 'not-allowed';
                indicator.style.opacity = '0.6';
            }
        });
    }
    
    validateCurrentStep() {
        const currentStepElement = this.steps[this.currentStep];
        const inputs = currentStepElement.querySelectorAll('input, select, textarea');
        let isValid = true;
        
        inputs.forEach(input => {
            if (input.hasAttribute('required') && !input.value.trim()) {
                input.classList.add('is-invalid');
                isValid = false;
            } else if (input.type === 'email' && input.value && !validateEmail(input.value)) {
                input.classList.add('is-invalid');
                isValid = false;
            } else {
                input.classList.remove('is-invalid');
            }
        });
        
        return isValid;
    }
}

// ============ Data Table Enhancement ============
function initDataTable(selector, options = {}) {
    const table = document.querySelector(selector);
    if (!table) return null;
    
    // Add responsive wrapper
    if (!table.parentElement.classList.contains('table-responsive')) {
        const wrapper = document.createElement('div');
        wrapper.className = 'table-responsive';
        table.parentNode.insertBefore(wrapper, table);
        wrapper.appendChild(table);
    }
    
    // Add sorting functionality
    const headers = table.querySelectorAll('th[data-sortable]');
    headers.forEach(header => {
        header.style.cursor = 'pointer';
        header.innerHTML += ' <i class="fas fa-sort"></i>';
        
        header.addEventListener('click', function() {
            sortTable(table, Array.from(header.parentNode.children).indexOf(header));
        });
    });
    
    return table;
}

function sortTable(table, columnIndex) {
    const tbody = table.querySelector('tbody');
    const rows = Array.from(tbody.querySelectorAll('tr'));
    const isAscending = table.dataset.sortOrder !== 'asc';
    
    rows.sort((a, b) => {
        const aText = a.children[columnIndex].textContent.trim();
        const bText = b.children[columnIndex].textContent.trim();
        
        if (!isNaN(aText) && !isNaN(bText)) {
            return isAscending ? aText - bText : bText - aText;
        }
        
        return isAscending ? 
            aText.localeCompare(bText) : 
            bText.localeCompare(aText);
    });
    
    rows.forEach(row => tbody.appendChild(row));
    table.dataset.sortOrder = isAscending ? 'asc' : 'desc';
    
    // Update sort icons
    const headers = table.querySelectorAll('th[data-sortable] i');
    headers.forEach(icon => {
        icon.className = 'fas fa-sort';
    });
    
    const currentHeader = table.querySelectorAll('th')[columnIndex].querySelector('i');
    currentHeader.className = isAscending ? 'fas fa-sort-up' : 'fas fa-sort-down';
}

// ============ Utility Functions ============
function validateEmail(email) {
    const re = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
    return re.test(email);
}

function validatePhone(phone) {
    const re = /^[\+]?[0-9\s\-\(\)]{10,}$/;
    return re.test(phone);
}

function showLoading(element, text = 'Processing...') {
    const originalText = element.textContent;
    element.disabled = true;
    element.innerHTML = `
        <span class="loading-spinner me-2"></span>
        ${text}
    `;
    element.dataset.originalText = originalText;
}

function hideLoading(element) {
    const originalText = element.dataset.originalText || 'Submit';
    element.disabled = false;
    element.innerHTML = originalText;
}

function showToast(message, type = 'success', duration = 5000) {
    const toastContainer = getOrCreateToastContainer();
    const toastId = 'toast-' + Date.now();
    
    const toastHtml = `
        <div id="${toastId}" class="toast align-items-center text-white bg-${type} border-0" role="alert" aria-live="assertive" aria-atomic="true">
            <div class="d-flex">
                <div class="toast-body">
                    <i class="fas fa-${getToastIcon(type)} me-2"></i>
                    ${message}
                </div>
                <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast" aria-label="Close"></button>
            </div>
        </div>
    `;
    
    toastContainer.insertAdjacentHTML('beforeend', toastHtml);
    
    const toastElement = document.getElementById(toastId);
    const toast = new bootstrap.Toast(toastElement, { delay: duration });
    
    toast.show();
    
    // Auto remove after hiding
    toastElement.addEventListener('hidden.bs.toast', function() {
        this.remove();
    });
    
    return toast;
}

function getOrCreateToastContainer() {
    let container = document.getElementById('toast-container');
    if (!container) {
        container = document.createElement('div');
        container.id = 'toast-container';
        container.className = 'toast-container position-fixed top-0 end-0 p-3';
        container.style.zIndex = '1055';
        document.body.appendChild(container);
    }
    return container;
}

function getToastIcon(type) {
    const icons = {
        success: 'check-circle',
        danger: 'exclamation-circle',
        warning: 'exclamation-triangle',
        info: 'info-circle'
    };
    return icons[type] || 'info-circle';
}

function debounce(func, wait, immediate) {
    let timeout;
    return function executedFunction(...args) {
        const later = () => {
            timeout = null;
            if (!immediate) func(...args);
        };
        const callNow = immediate && !timeout;
        clearTimeout(timeout);
        timeout = setTimeout(later, wait);
        if (callNow) func(...args);
    };
}

function throttle(func, limit) {
    let inThrottle;
    return function() {
        const args = arguments;
        const context = this;
        if (!inThrottle) {
            func.apply(context, args);
            inThrottle = true;
            setTimeout(() => inThrottle = false, limit);
        }
    };
}

// ============ Export Functions ============
window.MultiStepForm = MultiStepForm;
window.initDataTable = initDataTable;
window.validateEmail = validateEmail;
window.validatePhone = validatePhone;
window.showLoading = showLoading;
window.hideLoading = hideLoading;
window.showToast = showToast;
window.debounce = debounce;
window.throttle = throttle;

// ============ Service Worker Registration ============
// ============ Logout Confirmation ============
function initLogoutConfirmation() {
    // Find logout forms using the logout-form class
    const logoutForms = document.querySelectorAll('form.logout-form');
    
    logoutForms.forEach(form => {
        const submitButton = form.querySelector('button[type="submit"]');
        
        if (submitButton) {
            form.addEventListener('submit', function(e) {
                e.preventDefault();
                
                // Show confirmation modal
                const confirmLogout = confirm('Are you sure you want to logout?');
                
                if (confirmLogout) {
                    // Show loading state
                    const originalText = submitButton.innerHTML;
                    submitButton.innerHTML = '<i class="fas fa-spinner fa-spin me-2"></i>Logging out...';
                    submitButton.disabled = true;
                    
                    // Submit the form after a short delay for UX
                    setTimeout(() => {
                        form.submit();
                    }, 500);
                }
            });
        }
    });
}

// ============ Admin Sidebar ============
function initAdminSidebar() {
    const sidebarToggle = document.querySelector('[data-bs-toggle="offcanvas"][data-bs-target="#adminSidebar"]');
    const sidebar = document.getElementById('adminSidebar');
    
    if (!sidebar) return;
    
    // Handle sidebar toggle for mobile
    if (sidebarToggle) {
        sidebarToggle.addEventListener('click', function() {
            sidebar.classList.toggle('show');
        });
    }
    
    // Close sidebar when clicking outside on mobile
    document.addEventListener('click', function(e) {
        if (window.innerWidth < 992) {
            if (!sidebar.contains(e.target) && !sidebarToggle?.contains(e.target)) {
                sidebar.classList.remove('show');
            }
        }
    });
    
    // Highlight active sidebar link
    const currentPath = window.location.pathname;
    const sidebarLinks = document.querySelectorAll('.sidebar-link');
    
    sidebarLinks.forEach(link => {
        const linkPath = new URL(link.href, window.location.origin).pathname;
        if (currentPath === linkPath || (currentPath !== '/' && linkPath.includes(currentPath))) {
            link.classList.add('active');
        } else {
            link.classList.remove('active');
        }
    });
}

// Commented out until sw.js is implemented
// if ('serviceWorker' in navigator) {
//     window.addEventListener('load', function() {
//         navigator.serviceWorker.register('/sw.js')
//             .then(function(registration) {
//                 console.log('ServiceWorker registration successful');
//             })
//             .catch(function(err) {
//                 console.log('ServiceWorker registration failed');
//             });
//     });
// }