// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.ComponentModel.DataAnnotations;
using CogiArt.Dictor.Api.Domain.Constants;
using CogiArt.Dictor.Api.Presentation.Constants;
using Microsoft.AspNetCore.Mvc;

namespace CogiArt.Dictor.Api.Presentation.Requests;

/// <summary>
/// The next owner message of an order sent as <c>multipart/form-data</c>: the text, the attached files (field <c>files</c>, repeated) and
/// the owner's consent that values typed in for placeholders go to the model (<c>confirmInsertedValues</c>).
/// </summary>
public sealed class ReviseOrderForm
{
    [StringLength(OrderLimits.OwnerTextMaxLength)]
    public string? Text { get; init; }

    [FromForm(Name = AttachmentRequestLimits.FilesFieldName)]
    public List<IFormFile>? Files { get; init; }

    public bool ConfirmInsertedValues { get; init; }

    public override string ToString() => nameof(ReviseOrderForm);
}
