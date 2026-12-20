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

                $('.modal table').DataTable().clear();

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

    function copyToClipboard() {
        var input = document.createElement("input");
        input.setAttribute("value", "print screen disabled!");
		
        document.body.appendChild(input);
        
		input.select();
        
		document.execCommand("copy");
        document.body.removeChild(input);
    }

    //$(window).keyup(function (e) {
    //    if (e.keyCode == 44) {
    //        copyToClipboard();
    //    }
    //});

    $('body').on('keydown', function (e) {
        if (e.keyCode == 44) {
            copyToClipboard();
            return false;
        }
    });

    $('body').on('keyup', function (e) {
        if (e.keyCode == 44) {
            copyToClipboard();
            return false;
        }
    });

    $('body').on('keypress', function (e) {
        if (e.keyCode == 44) {
            copyToClipboard();
            return false;
        }
    });
});