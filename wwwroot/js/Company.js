var dataTable1;
$(document).ready(function () {

    if ($.fn.DataTable.isDataTable('#companyTable')) {
        $('#companyTable').DataTable().clear().destroy();
    }
    dataTable1= $('#companyTable').DataTable({
        ajax: {
            url: '/Admin/Company/GetAll',
            type: 'GET',
            dataSrc: 'data'
        },
        columns: [
            { data: 'companyName', "width": "20%" },      
            { data: 'streetAddress', "width": "20%" },          
            { data: 'city', "width": "10%" },     
            { data: 'postalCode', "width": "10%" },     
            { data: 'phoneNumber', "width": "10%" },
            {
                data: 'companyId',
                orderable: false,
                searchable: false,
                render: function (data) {
                    return `<div class="w-75 btn-group" role="group">
                                <a href="/Admin/Company/UpSertCompany?id=${data}" class="btn btn-primary"><i class="bi bi-pencil-square"></i></a>
                                 <a onclick="Delete('/Admin/Company/Delete?id=${data}')" class="btn btn-danger" style="cursor:pointer;">
                    <i class="bi bi-archive-fill"></i>
                </a>
                            </div>`;
                },
                width: "15%"
            }
        ]
    });
});

function Delete(url) {
    Swal.fire({
        title: "Are you sure?",
        text: "You won't be able to revert this!",
        icon: "warning",
        showCancelButton: true,
        confirmButtonColor: "#3085d6",
        cancelButtonColor: "#d33",
        confirmButtonText: "Yes, delete it!"
    }).then((result) => {
        if (result.isConfirmed) {
            $.ajax({
                url: url,
                type: 'DELETE',
                success: function (data) {
                    dataTable1.ajax.reload();
                    toastr.success(data.message);
                }
            })
        }
    });
}