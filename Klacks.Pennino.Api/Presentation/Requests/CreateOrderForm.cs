// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

using System.ComponentModel.DataAnnotations;
using Klacks.Pennino.Api.Domain.Constants;
using Klacks.Pennino.Api.Presentation.Constants;
using Microsoft.AspNetCore.Mvc;

namespace Klacks.Pennino.Api.Presentation.Requests;

/// <summary>
/// A new order sent as <c>multipart/form-data</c>: the fields of <see cref="CreateOrderInput"/> and the attached files (field
/// <c>files</c>, repeated).
/// </summary>
public sealed class CreateOrderForm
{
    [StringLength(OrderLimits.OwnerTextMaxLength)]
    public string? Text { get; init; }

    public bool Verbatim { get; init; }

    [StringLength(OrderLimits.TemplateKeyMaxLength)]
    public string? TemplateKey { get; init; }

    [FromForm(Name = AttachmentRequestLimits.FilesFieldName)]
    public List<IFormFile>? Files { get; init; }

    public override string ToString() => nameof(CreateOrderForm);
}
