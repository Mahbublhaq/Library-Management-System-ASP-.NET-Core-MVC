document.addEventListener('DOMContentLoaded', function () {

    // Initialize tooltips
    var tooltipTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="tooltip"]'));
    var tooltipList = tooltipTriggerList.map(function (tooltipTriggerEl) {
        return new bootstrap.Tooltip(tooltipTriggerEl);
    });

    // Smooth scrolling for anchor links
    document.querySelectorAll('a[href^="#"]').forEach(anchor => {
        anchor.addEventListener('click', function (e) {
            e.preventDefault();
            const target = document.querySelector(this.getAttribute('href'));
            if (target) {
                target.scrollIntoView({
                    behavior: 'smooth',
                    block: 'start'
                });
            }
        });
    });

    // Enhanced search functionality
    const searchInput = document.querySelector('input[name="search"]');
    if (searchInput) {
        let searchTimeout;
        searchInput.addEventListener('input', function () {
            clearTimeout(searchTimeout);
            searchTimeout = setTimeout(() => {
                // Auto-search after 1 second of no typing
                if (this.value.length > 2 || this.value.length === 0) {
                    this.closest('form').submit();
                }
            }, 1000);
        });
    }

    // Enhanced image gallery
    function initImageGallery() {
        const thumbnails = document.querySelectorAll('.thumbnail');
        const mainImage = document.querySelector('.main-image');

        if (thumbnails.length > 0 && mainImage) {
            thumbnails.forEach((thumb, index) => {
                thumb.addEventListener('click', function () {
                    // Remove active class from all thumbnails
                    thumbnails.forEach(t => t.classList.remove('active'));

                    // Add active class to clicked thumbnail
                    this.classList.add('active');

                    // Update main image with fade effect
                    mainImage.style.opacity = '0.5';
                    setTimeout(() => {
                        mainImage.src = this.src;
                        mainImage.style.opacity = '1';
                    }, 150);
                });

                // Keyboard navigation
                thumb.addEventListener('keydown', function (e) {
                    if (e.key === 'Enter' || e.key === ' ') {
                        e.preventDefault();
                        this.click();
                    }
                });
            });
        }
    }

    // Enhanced form validation
    function initFormValidation() {
        const forms = document.querySelectorAll('form');
        forms.forEach(form => {
            form.addEventListener('submit', function (e) {
                const requiredFields = form.querySelectorAll('[required]');
                let isValid = true;

                requiredFields.forEach(field => {
                    if (!field.value.trim()) {
                        field.classList.add('is-invalid');
                        isValid = false;
                    } else {
                        field.classList.remove('is-invalid');
                        field.classList.add('is-valid');
                    }
                });

                if (!isValid) {
                    e.preventDefault();
                    // Scroll to first invalid field
                    const firstInvalid = form.querySelector('.is-invalid');
                    if (firstInvalid) {
                        firstInvalid.scrollIntoView({ behavior: 'smooth', block: 'center' });
                        firstInvalid.focus();
                    }
                }
            });
        });
    }

    // Real-time price calculator
    function initPriceCalculator() {
        const daysInput = document.getElementById('days');
        const priceDisplay = document.getElementById('calculatedPrice');
        const bookIdInput = document.getElementById('bookId');

        if (daysInput && priceDisplay && bookIdInput) {
            function updatePrice() {
                const days = parseInt(daysInput.value) || 7;
                const bookId = bookIdInput.value;

                // Show loading state
                priceDisplay.innerHTML = '<i class="fas fa-spinner fa-spin"></i>';

                fetch(`/Books/CalculatePrice?bookId=${bookId}&days=${days}`)
                    .then(response => response.json())
                    .then(data => {
                        priceDisplay.textContent = `৳${data.price}`;
                        priceDisplay.classList.add('animate__animated', 'animate__pulse');
                        setTimeout(() => {
                            priceDisplay.classList.remove('animate__animated', 'animate__pulse');
                        }, 1000);
                    })
                    .catch(error => {
                        console.error('Error calculating price:', error);
                        priceDisplay.textContent = 'Error';
                    });
            }

            daysInput.addEventListener('input', updatePrice);
            daysInput.addEventListener('change', updatePrice);
        }
    }

    // Initialize all functions
    initImageGallery();
    initFormValidation();
    initPriceCalculator();

    // Lazy loading for images
    if ('IntersectionObserver' in window) {
        const imageObserver = new IntersectionObserver((entries, observer) => {
            entries.forEach(entry => {
                if (entry.isIntersecting) {
                    const img = entry.target;
                    img.src = img.dataset.src;
                    img.classList.remove('loading');
                    observer.unobserve(img);
                }
            });
        });

        document.querySelectorAll('img[data-src]').forEach(img => {
            imageObserver.observe(img);
        });
    }

    // Enhanced notification system
    function showNotification(message, type = 'info', duration = 5000) {
        const notification = document.createElement('div');
        notification.className = `alert alert-${type} alert-dismissible fade show position-fixed`;
        notification.style.cssText = 'top: 20px; right: 20px; z-index: 9999; min-width: 300px;';

        notification.innerHTML = `
            ${message}
            <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
        `;

        document.body.appendChild(notification);

        // Auto remove after duration
        setTimeout(() => {
            if (notification.parentNode) {
                const bsAlert = new bootstrap.Alert(notification);
                bsAlert.close();
            }
        }, duration);
    }

    // Expose notification function globally
    window.showNotification = showNotification;
});

// Utility functions
function formatCurrency(amount) {
    return `৳${parseFloat(amount).toFixed(2)}`;
}

function formatTimeRemaining(expiryDate) {
    const now = new Date();
    const expiry = new Date(expiryDate);
    const remaining = expiry - now;

    if (remaining <= 0) return 'Expired';

    const days = Math.floor(remaining / (24 * 60 * 60 * 1000));
    const hours = Math.floor((remaining % (24 * 60 * 60 * 1000)) / (60 * 60 * 1000));
    const minutes = Math.floor((remaining % (60 * 60 * 1000)) / (60 * 1000));

    return `${days}d ${hours}h ${minutes}m`;
}

// Performance monitoring
if ('performance' in window) {
    window.addEventListener('load', () => {
        setTimeout(() => {
            const perfData = performance.getEntriesByType('navigation')[0];
            console.log(`Page load time: ${perfData.loadEventEnd - perfData.loadEventStart}ms`);
        }, 0);
    });
}