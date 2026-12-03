(function () {
    'use strict';

    document.getElementById('year').textContent = new Date().getFullYear();

    var filter = document.getElementById('filter');
    var rows = document.querySelectorAll('tbody tr');

    filter.addEventListener('input', function () {
        var query = filter.value.trim().toLowerCase();
        rows.forEach(function (row) {
            var visible = query === '' || row.textContent.toLowerCase().indexOf(query) !== -1;
            row.classList.toggle('hidden', !visible);
        });
    });
})();
