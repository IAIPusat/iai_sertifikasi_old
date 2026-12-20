function showAlert(message, formData, url) {
    message = message || 'Data yang telah diubah, tidak dapat dikembalikan.';
    
    swal({
        title: 'Apakah anda yakin?',
        text: message,
        type: 'warning',
        allowOutsideClick: false,
        allowEscapeKey: false,
        showCancelButton: true,
        customClass: 'swalustom',
        confirmButtonColor: '#e54a4e',
        cancelButtonColor: '#cdcdcd',
        confirmButtonText: ' &nbsp; Ya &nbsp; ',
        cancelButtonText: 'Tidak'
    }).then(function (isConfirm) {
        if (isConfirm) {
            submit({}, {
                url: url + '/Delete',
                type: 'post',
                data: formData
            });
        }
    });
};

function showAlertPartialView(divName, action, idAnggota, id) {
    //alert konfirmasi
    swal({
        title: 'Apakah anda yakin?',
        text: 'Data yang telah diubah, tidak dapat dikembalikan.',
        type: 'warning',
        allowOutsideClick: false,
        allowEscapeKey: false,
        showCancelButton: true,
        customClass: 'swalustom',
        confirmButtonColor: '#e54a4e',
        cancelButtonColor: '#cdcdcd',
        confirmButtonText: ' &nbsp; Ya &nbsp; ',
        cancelButtonText: 'Tidak'
    }).then(function (isConfirm) {
        if (isConfirm) {
            $('#' + divName).load(action + '?idAnggota=' + idAnggota + '&id=' + id);
        }
    })
    
};

function showAlertToActionLink(action , controller , idAnggota) {
    //alert konfirmasi
    swal({
        title: 'Apakah anda yakin?',
        text: 'Data yang telah diubah, tidak dapat dikembalikan.',
        type: 'warning',
        allowOutsideClick: false,
        allowEscapeKey: false,
        showCancelButton: true,
        customClass: 'swalustom',
        confirmButtonColor: '#e54a4e',
        cancelButtonColor: '#cdcdcd',
        confirmButtonText: ' &nbsp; Ya &nbsp; ',
        cancelButtonText: 'Tidak'
    }).then(function (isConfirm) {
        if (isConfirm) {
            window.location.href = '../../' + controller + '/' + action + '?idAnggota=' + idAnggota
        }
    })
};