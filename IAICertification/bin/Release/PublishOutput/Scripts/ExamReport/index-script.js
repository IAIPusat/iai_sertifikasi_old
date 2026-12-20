$(document).ready(function () {
    function safeText(data, type) {
        if (type !== 'display') return data;
        return $('<div>').text(data == null ? '' : data).html();
    }

    function renderStatus(data, type) {
        if (type !== 'display') return data;

        var status = data == null ? '' : String(data);
        var statusClass = status === 'Selesai' ? 'exam-report-status-complete' : 'exam-report-status-pending';
        return '<span class="exam-report-status ' + statusClass + '">' + safeText(status, type) + '</span>';
    }

    var table = $('#tutor-exam-report-table').DataTable({
        destroy: true,
        processing: true,
        serverSide: true,
        autoWidth: false,
        scrollX: true,
        pageLength: 10,
        order: [[2, 'desc']],
        ajax: {
            url: $('#tutor-exam-report-table').attr('data-ajax-url'),
            type: 'POST',
            data: function (request) {
                request.certificationId = $('#filter-certification').val();
                request.locationId = $('#filter-location').val();
                request.courseId = $('#filter-course').val();
                request.examDate = $('#filter-exam-date').val();
                request.__RequestVerificationToken = $('input[name="__RequestVerificationToken"]').first().val();
            }
        },
        columns: [
            { data: 'certification', render: safeText },
            { data: 'course', render: safeText },
            { data: 'examDate', render: safeText },
            { data: 'time', orderable: false, render: safeText },
            { data: 'location', render: safeText },
            { data: 'attended', render: safeText },
            { data: 'absent', render: safeText },
            { data: 'report', render: safeText },
            { data: 'status', render: renderStatus },
            {
                data: null,
                orderable: false,
                searchable: false,
                render: function (data, type, row) {
                    if (type !== 'display') return '';
                    return '<div class="exam-report-actions">' + row.download +
                        ' <a href="' + row.detailUrl + '" class="btn btn-info">Lihat Absensi</a></div>';
                }
            }
        ],
        language: {
            processing: 'Memuat data...',
            emptyTable: 'Belum ada jadwal ujian.',
            zeroRecords: 'Data tidak ditemukan.',
            search: 'Cari:',
            searchPlaceholder: 'Sertifikasi, subjek, lokasi...',
            lengthMenu: 'Tampilkan _MENU_ baris',
            info: 'Menampilkan _START_–_END_ dari _TOTAL_ data',
            infoEmpty: 'Tidak ada data',
            paginate: { previous: 'Sebelumnya', next: 'Berikutnya' }
        }
    });

    $('#apply-exam-report-filters').on('click', function () {
        table.ajax.reload();
    });

    $('#reset-exam-report-filters').on('click', function () {
        $('#filter-certification, #filter-location, #filter-course, #filter-exam-date').val('');
        table.ajax.reload();
    });

    $('table').on('click', '.btn-report', function (e) {
        e.preventDefault();

        var formData = new FormData();
        formData.set('examLocationId', $(this).attr('data-location-id') || $(this).attr('data'));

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
                    url: '/File/ExportToExcelTutor',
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
