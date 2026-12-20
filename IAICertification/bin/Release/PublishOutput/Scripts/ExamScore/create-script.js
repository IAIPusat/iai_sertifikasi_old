$(document).ready(function () {
    $('.btnCancel').click(function (e) {
        e.preventDefault();
        window.location.href = '/Marking/Detail';
    });
    $('.btnSave').click(function (e) {
        e.preventDefault();

        var data = new FormData();
        var count = 0;
        var error = 0;

        $('.essay-score-notes').each(function (index, elem) {
            var caseid = $(elem).attr('caseid');
            var score = $(elem).find('[name="EssayScores"]').val();
            var notes = $(elem).find('.essay-notes').val();

            if (score === "") {
                error++;
                $(elem).parent().find('span').text('Nilai tidak boleh kosong');
            }
            else if (score > 100 || score < 0) {
                error++;
                $(elem).parent().find('span').text('Nilai harus diantara 0 dan 100');
            }
            else {
                data.append('EssayScores[' + index + '].Key', caseid);
                data.append('EssayScores[' + index + '].Value.Score', score);
                data.append('EssayScores[' + index + '].Value.Notes', notes);
            }
        });

        $('.cases-score-notes').each(function (index, elem) {
            var caseid = $(elem).attr('caseid');
            var score = $(elem).find('[name="CasesScores"]').val();
            var notes = $(elem).find('.cases-notes').val();

            if (score === "") {
                error++;
                $(elem).parent().find('span').text('Nilai tidak boleh kosong');
            }
            else if (score > 100 || score < 0) {
                error++;
                $(elem).parent().find('span').text('Nilai harus diantara 0 dan 100');
            }
            else {
                data.append('CasesScores[' + index + '].Key', caseid);
                data.append('CasesScores[' + index + '].Value.Score', score);
                data.append('CasesScores[' + index + '].Value.Notes', notes);
            }
        });

        if (error == 0) {
            data.append('ExamScheduleRegistrationId', $('[name="ExamScheduleRegistrationId"]').val());

            //send to server
            submit({}, {
                url: '/ExamScore/Create',
                type: 'post',
                data: data,
                confirm: true
            });
        }

        //var request = new XMLHttpRequest();
        //request.open("POST", "/Corrector/CorrectionDetail");
        //request.send(data);
        //request.onreadystatechange = function () {
        //    if (request.readyState == 4) {//done
        //        var response = JSON.parse(request.responseText);
        //        if (request.status != 200 || response.status != 'success') {
        //            swal(
        //                'Error',
        //                'Simpan data error',
        //                'error'
        //            );
        //            return;
        //        }

        //        swal(
        //            'Success',
        //            'Data has been saved',
        //            'success'
        //        ).then(function (value) {

        //        }).then(function () {
        //            $('.btnSave').removeAttr('disabled');
        //            $('.btnSave').html('Simpan');
        //        });
        //    }
        //}

    });

    $('.btnRef').click(function (e) {
        e.preventDefault();

        //fetch from db
        var request = new XMLHttpRequest();
        request.open("GET", "/Marking/Reference?id=" + $(this).attr('exam_case_id'));
        request.send();
        request.onreadystatechange = function () {
            if (request.readyState == 4) {//done
                var response = JSON.parse(request.responseText);
                if (request.status != 200 || response.status != 'success') {
                    swal(
                        'Error',
                        'Ambil data referensi error',
                        'error'
                    );
                    return;
                }
                else {
                    $('#modalReference [name="Soal"]').html(response.data.Case);
                    $('#modalReference [name="Jawaban"]').html(response.data.Answer);
                    $('#modalReference [name="Referensi"]').val(response.data.Reference);
                    $('#modalReference [name="Silabus"]').val(response.data.Syllabus);
                    $('#modalReference [name="Materi"]').val(response.data.Course);
                    $('#modalReference [name="SubMateri"]').val(response.data.SubSyllabus);
                    $('#modalReference [name="LevelPemahaman"]').val(response.data.UnderstandingLevel);
                    $('#modalReference [name="TingkatKesulitan"]').val(response.data.CaseDifficulty);

                    if (response.data.Image != null)
                        $('#modalReference [name="Image"]').attr("src", '/Files/' + response.data.Image);
                    else
                        $('#modalReference [name="Image"]').parent().parent().hide();

                    if (response.data.AnswerImage != null)
                        $('#modalReference [name="AnswerImage"]').attr("src", '/Files/' + response.data.AnswerImage);
                    else
                        $('#modalReference [name="AnswerImage"]').parent().parent().hide();
                }

                $('#modalReference').modal('show');
            }
        };
    });
    $('#modalReference').modal({
        show: false,
    });
});