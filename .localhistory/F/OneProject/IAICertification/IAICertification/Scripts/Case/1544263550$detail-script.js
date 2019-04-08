$(document).ready(function () {
    $('form').on('change', 'input[type="file"][name="Case.Image"], input[type="file"][name="Case.AnswerImage"]', function () {
        var file = this;
        var name = $(this).attr('name');

        if (this.files && this.files[0]) {
            var reader = new FileReader();

            reader.onload = function (e) {
                $(file).parent().parent().parent().find('img')
                    .attr('src', e.target.result);
                $(file).parent().parent().parent().find('img').parent().removeClass('hidden');

                var data = new FormData();
                data.append("url", file.files[0]);
                $.ajax({
                    url: '/Image/Save',
                    data: data,
                    type: 'POST',
                    processData: false,
                    contentType: false,
                    success: function (response, status, jqXhr) {
                        if (name == "Case.AnswerImage") {
                            $(file).parent().find('input[type="hidden"]').val(response.message);
                        }
                        $(file).parent().parent().parent().find('img').attr('url', response.message);
                    }
                });
            };

            reader.readAsDataURL(this.files[0]);
        }

        $(file).parent().parent().parent().find('img').parent().show();
    });
});