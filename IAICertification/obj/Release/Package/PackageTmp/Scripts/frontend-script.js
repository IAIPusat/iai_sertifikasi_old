$(document).ready(function () {
    $('#navbarProfpic').click(function () {
        $('.navbarProfpicDdn').fadeToggle("fast");
    });

    var tabels = $('.table').not('.server-side-table').DataTable();

    $(window).scroll(function () {
        var aTop = 70;
        if ($(this).scrollTop() >= aTop) {
            $("#navbarOn").removeClass('headerOnTop');
        } else {
            $("#navbarOn").addClass('headerOnTop');
        }
    });

    $('[btn-type="back"]').click(function () {
        window.history.back();
    });

    $('body').on('click', 'img.popup-img', function () {
        var url = $(this).attr('src');

        var modal = '<div class="modal" id="imgModal" tabindex="-1" role="dialog">' +
            '  <div class="modal-dialog" role="document">' +
            '    <div class="modal-content">' +
            '      <div class="modal-header">' +
            '        <h5 class="modal-title">Preview Gambar</h5>' +
            '      </div>' +
            '      <div class="modal-body">' +
            '        <img src="' + url + '" style="width: 100%" />' +
            '      </div>' +
            '      <div class="modal-footer">' +
            '      </div>' +
            '    </div>' +
            '  </div>' +
            '</div>';

        $('body').append(modal);

        $('body').find('#imgModal').modal('show');
    });
});
