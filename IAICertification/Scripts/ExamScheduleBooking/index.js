(function ($) {
    'use strict';
    var page = 1, total = 0, pageSize = 20, listRequest, optionRequest, options, filters;
    var modal = $('#booking-modal');
    var defaultLogo = $('.booking-page').attr('data-default-logo');
    var certificationFilter = $('#booking-certification-filter'), courseFilter = $('#booking-course-filter');
    function renderCourseFilter() {
        var certificationId = certificationFilter.val();
        var courses = filters.filter(function (item) {
            return !certificationId || String(item.CertificationId) === certificationId;
        }).sort(function (a, b) { return a.Course.localeCompare(b.Course, 'id'); });
        courseFilter.empty().append($('<option value=""/>').text('Semua subjek ujian'));
        courses.forEach(function (item) {
            $('<option/>').val(item.CourseId).text(item.Course).appendTo(courseFilter);
        });
        courseFilter.prop('disabled', !courses.length);
    }
    function initFilters(items) {
        filters = items;
        var seen = Object.create(null);
        filters.forEach(function (item) {
            if (seen[item.CertificationId]) return;
            seen[item.CertificationId] = true;
            $('<option/>').val(item.CertificationId).text(item.Certification).appendTo(certificationFilter);
        });
        certificationFilter.prop('disabled', !items.length);
        renderCourseFilter();
    }
    function error(message) { $('#booking-error').text(message || 'Terjadi kesalahan. Silakan coba lagi.'); }
    function loadSchedules() {
        if (listRequest) listRequest.abort();
        $('#booking-message').text('Memuat jadwal...');
        $('#booking-cards').empty();
        $('#booking-prev, #booking-next').prop('disabled', true);
        listRequest = $.getJSON('/ExamScheduleBooking/Schedules', {
            certificationId: certificationFilter.val() || '',
            courseId: courseFilter.val() || '',
            examMonth: $('#booking-month-filter').val() || '',
            includeFilters: !filters,
            page: page
        })
            .done(function (response) {
                if (response.filters) initFilters(response.filters);
                page = response.page; total = response.total; pageSize = response.pageSize;
                $('#booking-message').text(total ? '' : 'Tidak ada jadwal untuk pilihan ini.');
                response.data.forEach(function (schedule) {
                    var card = $('<article class="booking-card"/>');
                    var heading = $('<div class="booking-card-heading"/>').appendTo(card);
                    var logo = $('<span class="booking-logo" aria-hidden="true"/>').appendTo(heading);
                    var fallback = $('<span class="booking-logo-fallback"/>')
                        .text($.trim(schedule.Certification || 'IAI').slice(0, 3).toUpperCase()).appendTo(logo);
                    var logoUrl = schedule.LogoUrl || defaultLogo;
                    if (logoUrl) {
                        $('<img alt="" loading="lazy" decoding="async"/>')
                            .on('load', function () { fallback.prop('hidden', true); })
                            .on('error', function () {
                                var img = $(this);
                                if (defaultLogo && img.attr('src') !== defaultLogo) img.attr('src', defaultLogo);
                                else img.remove();
                            })
                            .appendTo(logo).attr('src', logoUrl);
                    }
                    var title = $('<div class="booking-card-title"/>').appendTo(heading);
                    $('<h2 class="booking-card-cert"/>').text(schedule.Certification).appendTo(title);
                    var course = $('<div class="booking-card-course"/>').appendTo(title);
                    $('<span class="booking-card-course-label"/>').text('Subjek ujian').appendTo(course);
                    $('<span/>').text(schedule.Course).appendTo(course);
                    var meta = $('<div class="booking-card-meta"/>').appendTo(card);
                    $('<strong/>').text(schedule.Date).appendTo(meta);
                    $('<div/>').text('Pukul ' + schedule.Time).appendTo(meta);
                    $('<button type="button" class="btn btn-primary booking-card-action"/>').text('Pilih jadwal')
                        .append($('<span aria-hidden="true"/>').html('&rarr;'))
                        .on('click', function () { openSchedule(schedule); }).appendTo(card);
                    $('#booking-cards').append(card);
                });
                var pages = Math.max(1, Math.ceil(total / pageSize));
                $('#booking-page-number').text('Halaman ' + page + ' dari ' + pages);
                $('#booking-prev').prop('disabled', page <= 1);
                $('#booking-next').prop('disabled', page >= pages);
            }).fail(function (xhr, status) {
                if (status !== 'abort') $('#booking-message').text('Jadwal gagal dimuat. Silakan muat ulang.');
            });
    }
    function renderLocations(locations) {
        var list = $('#booking-location-list').empty();
        locations.forEach(function (item) {
            var full = item.Remaining === 0;
            var row = $('<label class="booking-location-option"/>').toggleClass('is-full', full).appendTo(list);
            $('<input type="radio" name="bookingLocation"/>').val(item.Id).prop('disabled', full).appendTo(row);
            var info = $('<span class="booking-location-info"/>').appendTo(row);
            $('<strong/>').text(item.Name).appendTo(info);
            if (item.Description) $('<small/>').text(item.Description).appendTo(info);
            var capacity = item.Remaining === null ? 'Tanpa batas' : full ? 'Habis' : 'Sisa ' + item.Remaining + ' kursi';
            $('<span class="booking-capacity"/>').text(capacity).appendTo(row);
        });
        var available = locations.filter(function (item) { return item.Remaining !== 0; });
        if (available.length === 1) list.find('input:not(:disabled)').prop('checked', true);
        return available.length;
    }
    function openSchedule(schedule) {
        if (optionRequest) optionRequest.abort();
        options = null;
        $('#booking-error, #booking-membership, #booking-location-list').empty();
        $('#booking-summary .booking-cert').text(schedule.Certification);
        $('.booking-summary-course').text(schedule.Course);
        $('.booking-summary-date').text(schedule.Date + ' | ' + schedule.Time);
        $('#booking-options').prop('hidden', true);
        $('#booking-loading').text('Memuat kepesertaan dan lokasi...');
        $('#booking-validate').prop('disabled', true);
        modal.modal('show');
        optionRequest = $.getJSON('/ExamScheduleBooking/Options', { id: schedule.Id })
            .done(function (response) {
                options = response;
                var membership = $('#booking-membership').empty();
                $('<option value=""/>').text('Pilih jenis kepesertaan').appendTo(membership);
                response.memberships.forEach(function (item) {
                    $('<option/>').val(item.Id).text(item.Name).appendTo(membership);
                });
                if (response.memberships.length === 1) membership.val(response.memberships[0].Id);
                var available = renderLocations(response.locations);
                $('#booking-options').prop('hidden', false);
                updateContinue();
                if (!available) error('Kuota semua lokasi untuk jadwal ini sudah habis.');
                if (!response.memberships.length) error('Jenis kepesertaan belum tersedia.');
            }).fail(function (xhr, status) {
                if (status !== 'abort') error('Pilihan jadwal gagal dimuat. Silakan pilih jadwal kembali.');
            }).always(function () { $('#booking-loading').empty(); });
    }
    function updateContinue() {
        var selected = options && $('#booking-membership').val() &&
            $('#booking-location-list input:checked:not(:disabled)').length;
        $('#booking-validate').prop('disabled', !selected);
    }
    modal.on('change', '#booking-membership, input[name="bookingLocation"]', updateContinue);
    certificationFilter.on('change', function () {
        renderCourseFilter();
        page = 1;
        loadSchedules();
    });
    $('#booking-course-filter, #booking-month-filter').on('change', function () { page = 1; loadSchedules(); });
    $('#booking-prev').on('click', function () { if (page > 1) { page--; loadSchedules(); } });
    $('#booking-next').on('click', function () { if (page * pageSize < total) { page++; loadSchedules(); } });
    modal.on('hide.bs.modal', function () { if (optionRequest) optionRequest.abort(); });
    $('#booking-validate').on('click', function () {
        var membership = $('#booking-membership').val();
        var location = $('#booking-location-list input:checked').val();
        if (!membership || !location || !options) { error('Pilih jenis kepesertaan dan lokasi.'); return; }
        var url = $('#booking-validate').attr('data-review-url');
        window.location.href = url + '?locationId=' + encodeURIComponent(location) + '&membershipTypeId=' + encodeURIComponent(membership);
    });
    loadSchedules();
}(jQuery));
