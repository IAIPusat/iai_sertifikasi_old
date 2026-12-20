$(document).ready(function () {
    $('.tableHistory').DataTable().order([[7, "asc"]]).draw();
    $('body').on('click', '.btnSee', function () {
        var id = $(this).attr('exam_schedule_id');
        var formData = new FormData();
        formData.set('__RequestVerificationToken', document.getElementsByName('__RequestVerificationToken')[0].value);

        var request = new XMLHttpRequest();
        request.open("POST", "/Marking/GetScoreDetail?id=" + id);
        request.send(formData);
        request.onreadystatechange = function () {
            if (request.readyState == 4) {//done
                var response = JSON.parse(request.responseText);

                var tbl = $('.tableDetail tbody');

                if (response.length > 0) {
                    tbl.empty();
                }

                for (var idx in response) {
                    var each = response[idx];

                    tbl.append(
                        '<tr>' +
                        '<td rowspan="3">' + (parseInt(idx) + 1) + '</td>' +
                        '<td rowspan="3">' + each.RegistrationDetailId + '</td>' +
                        '<td rowspan="3">' + each.Member.MemberId + '</td>' +
                        //'<td rowspan="3">' + each.Member.Name + '</td>' +
                        '<td>Ganda</td>' +
                        '<td>' + each.MultipleChoiceScore + '</td>' +
                        '</tr>' +
                        '<tr>' +
                        '<td>Isian</td>' +
                        '<td>' + each.EssayScore + '</td>' +
                        '</tr>' +
                        '<tr>' +
                        '<td>Studi Kasus</td>' +
                        '<td>' + each.CasesScore + '</td>' +
                        '</tr>'
                    );
                }
                $('.tableDetail').DataTable();
            }
        };

        $('#modalHistory').modal('show');
    });
    $('#modalHistory').modal({
        show: false,
    });
});