// Adds items to the cart without reloading the page, so the shopper keeps their scroll position.
// Forms marked with data-cart-form post to the normal AddToCart action, which answers with JSON
// when the request asks for it. If JavaScript is off, the forms still work with a normal post.
(function () {
    'use strict';

    function setCartCount(count) {
        document.querySelectorAll('[data-cart-count]').forEach(function (el) {
            el.textContent = count;
            el.classList.toggle('d-none', count <= 0);
            el.setAttribute('aria-label', count + ' items in your cart');
        });
    }

    function setProductQuantity(productId, quantity) {
        document.querySelectorAll('[data-cart-line][data-product-id="' + productId + '"]').forEach(function (line) {
            var qty = line.querySelector('[data-cart-qty]');
            if (qty) qty.textContent = quantity;
            line.classList.toggle('d-none', quantity <= 0);
        });
    }

    function showStatus(form, message, isError) {
        var status = form.querySelector('[data-cart-status]');
        if (!status) return;
        status.textContent = message;
        status.classList.toggle('text-danger', isError);
        status.classList.toggle('text-success', !isError);
    }

    document.addEventListener('submit', function (event) {
        var form = event.target;
        if (!(form instanceof HTMLFormElement) || !form.hasAttribute('data-cart-form')) return;

        event.preventDefault();

        var button = form.querySelector('button[type="submit"]');
        if (button) button.disabled = true;

        fetch(form.action, {
            method: 'POST',
            body: new FormData(form),
            credentials: 'same-origin',
            headers: { 'Accept': 'application/json', 'X-Requested-With': 'XMLHttpRequest' }
        })
            .then(function (response) {
                // Signed out: the server answers 401 to AJAX requests, so send the shopper to sign in and come back here.
                if (response.status === 401) {
                    window.location.href = '/Auth/UserLogin?returnUrl=' + encodeURIComponent(window.location.pathname + window.location.search);
                    return null;
                }

                var type = response.headers.get('content-type') || '';
                if (type.indexOf('application/json') === -1) {
                    if (response.redirected) {
                        // Followed a redirect to a normal page (for example the sign-in page): go there.
                        window.location.href = response.url;
                        return null;
                    }
                    throw new Error('Unexpected response ' + response.status + ' from the cart.');
                }
                return response.json();
            })
            .then(function (data) {
                if (!data) return;
                if (data.success) {
                    setProductQuantity(data.productId, data.quantityInCart);
                    setCartCount(data.cartCount);
                }
                showStatus(form, data.message, !data.success);
            })
            .catch(function (error) {
                console.error('Add to cart failed:', error);
                showStatus(form, 'Could not add to your cart. Please try again.', true);
            })
            .finally(function () {
                if (button) button.disabled = false;
            });
    });
})();
