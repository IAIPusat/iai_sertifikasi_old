$(document).ready(function () {
    window.history.forward();

    $('.ck-editor').each((idx, elm) => {
        CKEDITOR.replace(elm.id);
    });

    $('.modal button[btn-type="save"]').on('click', function () {
        var id = $(this).attr('data-id');

        var formData = new FormData();
        formData.set('detailId', id);

        submit({}, {
            url: '/Exam/FinishExam',
            data: formData,
            type: 'post'
        });
    })

    $('button[name="btn-finish"]').on('click', function () {
        var formData = new FormData()

        submit({}, {
            url: '/Exam/GetFinishData',
            data: formData,
            type: 'post',
            success: function (response) {
                var data = JSON.parse(response);

                var temp = {
                    'Pilihan Ganda': 'Pilihan Ganda',
                    'Isian': 'Isian',
                    'Kasus': 'Kasus'
                };

                $.each(data, function (index, value) {
                    console.log(temp[index]);
                    console.log(value);
                    console.log(value.Key);
                    console.log(value.Value);
                    
                    $('.modal table').DataTable().row.add([
                        index,
                        value.Key,
                        (value.Value - value.Key),
                        value.Value
                    ]).draw()
                });

                $('.modal').modal('show');
            }
        });
    });

    $('body').on('keydown', function (e) {
        console.log('down');
        console.log(e);

        e.preventDefault();

        if (e.keyCode == 44)
            return false;
    });

    $('body').on('keyup', function (e) {
        console.log('up');
        console.log(e);

        e.preventDefault();

        if (e.keyCode == 44)
            return false;
    });

    $('body').on('keypress', function (e) {
        console.log('press');
        console.log(e);

        e.preventDefault();

        if (e.keyCode == 44)
            return false;
    });
});