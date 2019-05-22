$(document).ready(function () {
    index('/ExamSchedule', 'Jadwal ujian harus dipilih');

    $('button[name="btn-synchronize"]').on('click', function () {
        var btn = $(this);

        var formData = new FormData();
        formData.set("id", $(this).attr('data-id').trim());

        submit({}, {
            url: '/ExamSchedule/Synchronize',
            data: formData,
            type: 'post',
            loading: true,
            success: function (response) {
                swal('Berhasil', response, 'success').then((data) => {
                    window.location.reload();
                });
                
            }
        });
    });
});