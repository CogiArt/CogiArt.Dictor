// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.ComponentModel.DataAnnotations;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Presentation.Constants;
using Microsoft.AspNetCore.Mvc;

namespace Klacks.Pennino.Api.Presentation.Requests;

/// <summary>
/// The next owner message of an order sent as <c>multipart/form-data</c>: the text and the attached files (field <c>files</c>, repeated).
/// </summary>
public sealed class ReviseOrderForm
{
    [StringLength(OrderLimits.OwnerTextMaxLength)]
    public string? Text { get; init; }

    [FromForm(Name = AttachmentRequestLimits.FilesFieldName)]
    public List<IFormFile>? Files { get; init; }

    public override string ToString() => nameof(ReviseOrderForm);
}
