using Lexora.Domain.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace Lexora.Infrastructure.OpenApi;

// Response documentation lives here. ApiResponseExtensions handles actual HTTP results.
public class ResponseConvention : IApplicationModelConvention
{
    public void Apply(ApplicationModel application)
    {
        foreach (var controller in application.Controllers)
        foreach (var action in controller.Actions)
        {
            var key = controller.ControllerName + "." + action.ActionName;
            if (controller.ControllerName == "Health") continue;
            var success = key switch
            {
                "Clients.Create" => new ProducesResponseTypeAttribute(typeof(ClientDetails), 201),
                "Clients.Search" => new ProducesResponseTypeAttribute(typeof(List<ClientDetails>), 200),
                "Dashboard.Get" => new ProducesResponseTypeAttribute(typeof(WorkspaceDashboard), 200),
                "Auth.Csrf" => new ProducesResponseTypeAttribute(typeof(CsrfToken), 200),
                "Auth.Login" or "Auth.Session" => new ProducesResponseTypeAttribute(typeof(AdminProfile), 200),
                "Matters.Open" => new ProducesResponseTypeAttribute(typeof(Guid), 201),
                "Matters.Search" => new ProducesResponseTypeAttribute(typeof(MatterPage), 200),
                "Matters.Get" => new ProducesResponseTypeAttribute(typeof(MatterSummary), 200),
                "MatterTasks.List" => new ProducesResponseTypeAttribute(typeof(MatterTaskPage), 200),
                "MatterNotes.List" => new ProducesResponseTypeAttribute(typeof(MatterNotePage), 200),
                "Documents.List" => new ProducesResponseTypeAttribute(typeof(DocumentPage), 200),
                "SignatureRequests.List" => new ProducesResponseTypeAttribute(typeof(List<SignatureRequestDetails>), 200),
                "UploadRequests.List" => new ProducesResponseTypeAttribute(typeof(UploadRequestPage), 200),
                "AdminNotifications.List" => new ProducesResponseTypeAttribute(typeof(AdminNotificationPage), 200),
                "MatterActivity.List" => new ProducesResponseTypeAttribute(typeof(MatterActivityPage), 200),
                "AdminNotifications.MarkRead" => new ProducesResponseTypeAttribute(204),
                "UploadRequests.Create" => new ProducesResponseTypeAttribute(typeof(CreatedUploadRequest), 201),
                "UploadRequests.Review" => new ProducesResponseTypeAttribute(typeof(CreatedUploadRequest), 201),
                "UploadRequests.Revoke" or "PublicUpload.Submit" => new ProducesResponseTypeAttribute(204),
                "PublicUpload.Inspect" => new ProducesResponseTypeAttribute(typeof(UploadRequestPreview), 200),
                "PublicSignature.Inspect" => new ProducesResponseTypeAttribute(typeof(SignaturePreview), 200),
                "PublicSignature.Start" or "PublicSignature.Complete" => new ProducesResponseTypeAttribute(204),
                "SignatureRequests.Create" => new ProducesResponseTypeAttribute(typeof(SignatureRequestDetails), 201),
                "AdminSignatures.Sign" => new ProducesResponseTypeAttribute(typeof(AdminSignatureDetails), 201),
                "AdminSignatures.Get" => new ProducesResponseTypeAttribute(typeof(AdminSignatureDetails), 200),
                "AdminSignatures.Download" => new ProducesResponseTypeAttribute(typeof(byte[]), 200, "application/pdf"),
                "SignatureRequests.Revoke" => new ProducesResponseTypeAttribute(204),
                "Documents.History" => new ProducesResponseTypeAttribute(typeof(DocumentPage), 200),
                "Documents.UploadVersion" => new ProducesResponseTypeAttribute(typeof(DocumentDetails), 201),
                "Documents.Rename" => new ProducesResponseTypeAttribute(204),
                "Documents.Upload" => new ProducesResponseTypeAttribute(typeof(DocumentDetails), 201),
                "Documents.Read" or "PublicSignature.Download" or "SignatureRequests.Signed" => new ProducesResponseTypeAttribute(typeof(byte[]), 200, "application/pdf"),
                "MatterNotes.Create" => new ProducesResponseTypeAttribute(typeof(MatterNoteDetails), 201),
                "MatterTasks.Create" => new ProducesResponseTypeAttribute(typeof(MatterTaskDetails), 201),
                "MatterTasks.SetCompleted" => new ProducesResponseTypeAttribute(204),
                "Clients.Rename" or "Matters.Edit" or "Matters.Archive" or "Auth.Logout" => new ProducesResponseTypeAttribute(204),
                _ => null
            };
            if (success is not null) action.Filters.Add(success);
            if (key == "UploadRequests.Create")
                action.Filters.Add(new ProducesResponseTypeAttribute(typeof(ProblemDetails), 409));
            if (key == "UploadRequests.Review")
            {
                action.Filters.Add(new ProducesResponseTypeAttribute(204));
                action.Filters.Add(new ProducesResponseTypeAttribute(typeof(ProblemDetails), 409));
                action.Filters.Add(new ProducesResponseTypeAttribute(413));
            }
            if (key == "Auth.Csrf") continue;
            if (controller.ControllerName is "PublicSignature" or "PublicUpload")
            {
                action.Filters.Add(new ProducesResponseTypeAttribute(typeof(ValidationProblemDetails), 400));
                action.Filters.Add(new ProducesResponseTypeAttribute(typeof(ProblemDetails), 404));
                if (key == "PublicSignature.Complete") action.Filters.Add(new ProducesResponseTypeAttribute(typeof(ProblemDetails), 409));
                action.Filters.Add(new ProducesResponseTypeAttribute(413));
                action.Filters.Add(new ProducesResponseTypeAttribute(429));
                continue;
            }
            if (controller.ControllerName is "SignatureRequests" or "AdminSignatures" or "UploadRequests") action.Filters.Add(new ProducesResponseTypeAttribute(typeof(ProblemDetails), 404));
            if (key is "AdminNotifications.MarkRead" or "MatterActivity.List") action.Filters.Add(new ProducesResponseTypeAttribute(typeof(ProblemDetails), 404));
            if (key == "SignatureRequests.Create") action.Filters.Add(new ProducesResponseTypeAttribute(typeof(ProblemDetails), 409));
            if (key == "AdminSignatures.Sign") action.Filters.Add(new ProducesResponseTypeAttribute(typeof(ProblemDetails), 409));
            action.Filters.Add(new ProducesResponseTypeAttribute(typeof(ProblemDetails), 401));
            action.Filters.Add(new ProducesResponseTypeAttribute(typeof(ProblemDetails), 403));
            action.Filters.Add(new ProducesResponseTypeAttribute(typeof(ValidationProblemDetails), 400));
            if (key is "Documents.Upload" or "Documents.UploadVersion") action.Filters.Add(new ProducesResponseTypeAttribute(typeof(ProblemDetails), 413));
            if (controller.ControllerName is "Documents" or "MatterTasks" or "MatterNotes" || key is "Clients.Rename" or "Matters.Open" or "Matters.Edit" or "Matters.Archive" or "Matters.Get")
                action.Filters.Add(new ProducesResponseTypeAttribute(typeof(ProblemDetails), 404));
            if (key == "Auth.Login")
                action.Filters.Add(new ProducesResponseTypeAttribute(typeof(ProblemDetails), 429));
        }
    }
}
