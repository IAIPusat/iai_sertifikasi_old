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
                //all.push('"Sertifikasi","' + data.Certification + '"');
                //all.push('"Subjek Ujian","' + data.Course + '"');
                //all.push('"Tanggal Ujian","' + data.ExamSchedule.ExamDate + '"');
                //all.push('"Waktu Ujian","' + data.ExamSchedule.StartTime + " - " + data.ExamSchedule.EndTime + '"');
                //all.push('"Wilayah","' + data.Region + '"');
                //all.push('"Lokasi","' + data.Location + '"');
                //all.push('');
                all.push('"Sertifikasi","Subjek Ujian","Tanggal Ujian","Waktu UJian","Wilayah","Lokasi","EmailIAI","No Peserta","Nama","Jenis Kepesertaan","Status Kehadiran"');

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
                    //var clone = row.cloneNode(true); // copy children too
                    //clone.id = idx; // change id or other attributes/contents
                    //clone.class = "data";
                    //clone.children[0].innerHTML = val.ExamScheduleRegistrationId;
                    ////clone.children[1].innerHTML = data.members[val.MemberId].MemberId;
                    ////clone.children[2].innerHTML = data.members[val.MemberId].Name;
                    //clone.children[3].innerHTML = val.MembershipType;
                    //tbody.append(clone);

                    all.push('"' + data.Certification + '","' + data.Course + '","' + data.ExamSchedule.ExamDate + '","' + data.ExamSchedule.StartTime + " - " + data.ExamSchedule.EndTime + '","' + data.Region + '","' + data.Location + '","' + val.EmailIAI + '","' + val.MemberId + '","' + data.members[val.EmailIAI].Name + '","' + val.MembershipType + '","' + val.Status + '"');

                });

                all = all.join('\n');

                //row.remove();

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

                var filename = data.Course + "-" + data.ExamSchedule.ExamDate.replace("/", "-").replace("/", "-") + "-" + data.ExamSchedule.StartTime.replace(":",".") + "-" + data.Location;

                var formData = new FormData();
                formData.set("data", all);
                formData.set("title", filename);

                submit({}, {
                    url: '/File/ExportToExcel',
                    data: formData,
                    type: 'post',
                    success: function (response) {
                        var a = '<a id="link-download" download="' + filename + '.xlsx" href="' + response + '"></a>'
                        $('body').append(a);

                        $('body').find('a#link-download')[0].click();
                        $('body').find('a#link-download').remove();
                    }
                });

                //var fileType = "text/csv";

                //var blobData = new Blob([all], {
                //    type: fileType
                //});

                //var fileName = data.Course + "-" + data.ExamSchedule.ExamDate + "-" + data.ExamSchedule.StartTime + "-" + data.Location + '.csv';

                //saveAs(blobData, fileName);
            }
        });
    });
    $('#btnCancel').on('click', function () {
        window.location.href = '/Exam/Report';
    });
});