// Fixed FAQ panel: opens from the help button, lists predefined questions, and closes with Escape.
// Focus moves into the panel when it opens and returns to the button when it closes. Tab stays inside while it is open.
(function () {
    'use strict';

    var fab = document.getElementById('help-fab');
    var panel = document.getElementById('help-panel');
    if (!fab || !panel) return;

    var closeButton = panel.querySelector('.help-close');

    function focusable() {
        return Array.prototype.slice.call(panel.querySelectorAll('button, a[href]'))
            .filter(function (el) { return !el.disabled && el.offsetParent !== null; });
    }

    function open() {
        panel.hidden = false;
        fab.setAttribute('aria-expanded', 'true');
        var items = focusable();
        (items[0] || panel).focus();
    }

    function close(returnFocus) {
        panel.hidden = true;
        fab.setAttribute('aria-expanded', 'false');
        if (returnFocus) fab.focus();
    }

    fab.addEventListener('click', function () {
        if (panel.hidden) open(); else close(true);
    });

    closeButton.addEventListener('click', function () { close(true); });

    document.addEventListener('keydown', function (event) {
        if (panel.hidden) return;

        if (event.key === 'Escape') {
            event.preventDefault();
            close(true);
            return;
        }

        if (event.key === 'Tab') {
            var items = focusable();
            if (items.length === 0) return;
            var first = items[0];
            var last = items[items.length - 1];
            if (event.shiftKey && document.activeElement === first) {
                event.preventDefault();
                last.focus();
            } else if (!event.shiftKey && document.activeElement === last) {
                event.preventDefault();
                first.focus();
            }
        }
    });

    panel.querySelectorAll('.help-q').forEach(function (question) {
        question.addEventListener('click', function () {
            var answer = document.getElementById(question.getAttribute('aria-controls'));
            var expanded = question.getAttribute('aria-expanded') === 'true';
            question.setAttribute('aria-expanded', String(!expanded));
            if (answer) answer.hidden = expanded;
        });
    });
})();
