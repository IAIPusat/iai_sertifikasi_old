$(document).ready(function () {
    $('input').iCheck({
        checkboxClass: 'icheckbox_flat-red',
        radioClass: 'iradio_flat-red'
    });

    $('input').css('position', 'relative');

    var tabels = $('.table').not('.server-side-table').DataTable({
        stateSave: false,
        autoWidth: false,
        destroy: true
    });
	
	$('body').on('ifChanged', 'input[name="select-all"]', function () {
        var parent = $(this).parents('table');
        var val = $(this).is(':checked');

        if (val)
            parent.DataTable().rows().every(function () {
                console.log(this.node());

                $(this.node()).find('input[type="checkbox"]').iCheck('check')
            });
        else 
            parent.DataTable().rows().every(function () {
                console.log(this.node());

                $(this.node()).find('input[type="checkbox"]').iCheck('uncheck')
            });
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
            '        <img src="'+url+'" style="width: 100%" />' +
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
