$(document).ready(function () {
    $('#date').datepicker({
        format: 'mm/dd/yyyy'
    });

    $('.btn-report').on('click', function (e) {
        e.preventDefault();

        var formData = new FormData();
        formData.set('examLocationId', $(this).attr('data'));

        submit({}, {
            url: '/ExamReport/GetDetail',
            data: formData,
            type: 'post',
            success: function (response) {
                var data = JSON.parse(response);
                
                var report = $('#report');

                var all = [];
                all.push('"Sertifikasi","' + data.Certification + '"');
                all.push('"Subjek Ujian","' + data.Course + '"');
                all.push('"Tanggal Ujian","' + data.ExamSchedule.ExamDate + '"');
                all.push('"Waktu Ujian","' + data.ExamSchedule.StartTime + " - " + data.ExamSchedule.EndTime + '"');
                all.push('"Wilayah","' + data.Region + '"');
                all.push('"Lokasi","' + data.Location + '"');
                all.push('');
                all.push('"EmailIAI","No Peserta","Nama","Jenis Kepesertaan"');

                $('#field-certification').html(data.Certification);
                $('#field-subject').html(data.Course);
                $('#field-date').html(data.ExamSchedule.ExamDate);
                $('#field-time').html(data.ExamSchedule.StartTime + " - " + data.ExamSchedule.EndTime);
                $('#field-location').html(data.Location);
                $('#field-region').html(data.Region);

                var tbody = $('#report tbody');
                $('#report tbody tr.data').remove();

                var row = document.getElementById("row-template"); // find row to copy

                $.each(data.ExamScheduleRegistrationDetails, function (idx, val) {
                    var clone = row.cloneNode(true); // copy children too
                    clone.id = idx; // change id or other attributes/contents
                    clone.class = "data";
                    clone.children[0].innerHTML = val.ExamScheduleRegistrationId;
                    //clone.children[1].innerHTML = data.members[val.MemberId].MemberId;
                    //clone.children[2].innerHTML = data.members[val.MemberId].Name;
                    clone.children[3].innerHTML = val.MembershipType;
                    tbody.append(clone);

                    all.push('"' + val.EmailIAI + '","' + val.MemberId + '","' + data.members[val.MemberId].Name + '","' + val.MembershipType + '"');

                });

                row.remove();

                //$('#field-certification').html(data.location.ExamSchedule.Course.Certification.Name);
                //$('#field-subject').html(data.location.ExamSchedule.Course.Name);
                //$('#field-date').html(moment(data.location.ExamSchedule.ExamDate).format('YYYY-MM-DD'));
                //$('#field-time').html(data.location.ExamSchedule.StartTime + " - " + data.location.ExamSchedule.EndTime);
                //$('#field-location').html(data.location.Location.Name);

                //var tbody = $('#report tbody');
                //$('#report tbody tr.data').remove();
                //$.each(data.location.ExamScheduleRegistrationDetails, function (idx, val) {
                //    var row = document.getElementById("row-template"); // find row to copy
                //    var clone = row.cloneNode(true); // copy children too
                //    clone.id = idx; // change id or other attributes/contents
                //    clone.class = "data";
                //    clone.children[0].innerHTML = val.ExamScheduleRegistrationId;
                //    clone.children[1].innerHTML = val.ExamScheduleRegistration.MemberId;
                //    clone.children[2].innerHTML = data.members[val.ExamScheduleRegistration.MemberId].Name;
                //    clone.children[3].innerHTML = val.ExamScheduleRegistration.MembershipType.Name;
                //    tbody.append(clone);
                //});

                var fileType = "application/vnd.ms-excel";

                var blobData = new Blob([document.getElementById("report-wrapper").innerHTML], {
                    type: fileType
                });

                var fileName = data.Course + "-" + data.ExamSchedule.ExamDate + "-" + data.ExamSchedule.StartTime + "-" + data.Location;

                saveAs(blobData, fileName);
            }
        });
    });
    $('#btnCancel').on('click', function () {
        window.location.href = '/Exam/Report';
    });
});