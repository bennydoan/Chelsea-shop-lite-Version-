var dataTable;

$(document).ready(function () {
    var url = window.location.search;
    var status = "all"; // default status
    
    // Determine status from URL parameters
    if (url.includes("inprocess")) {
        status = "inprocess";
    } else if (url.includes("completed")) {
        status = "completed";
    } else if (url.includes("pending")) {
        status = "pending";
    } else if (url.includes("approved")) {
        status = "approved";
    }
    
    loadDataTable(status);
});

function loadDataTable(status) {
    dataTable = $('#OrderTable').DataTable({
        ajax: {
            url: '/Admin/Order/GetAll?status=' + status,
            type: 'GET',
            dataSrc: 'data'
        },
        columns: [
            { data: 'id', width: "5%" },
            { data: 'name', width: "15%" },
            { data: 'phoneNumber', width: "15%" },
            { data: 'user.email', width: "20%" },
            { data: 'orderStatus', width: "10%" },
            { data: 'orderTotal', width: "10%" },
            {
                data: 'id',
                orderable: false,
                searchable: false,
                render: function (data) {
                    return `
                        <div class="w-75 btn-group" role="group">
                            <a href="/Admin/Order/Details?orderId=${data}" class="btn btn-primary mx-2">
                                <i class="bi bi-pencil-square"></i>
                            </a>
                        </div>
                    `;
                },
                width: "10%"
            }
        ]
    });
}