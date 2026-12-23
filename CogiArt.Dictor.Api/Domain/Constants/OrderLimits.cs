// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

namespace CogiArt.Dictor.Api.Domain.Constants;

/// <summary>
/// Size limits of an order: the owner's text of one round and every single letter field (subject, sender, recipient, place,
/// salutation, closing, signature). Also the lengths of the stored hash, storage key, file name and template key columns.
/// </summary>
public static class OrderLimits
{
    public const int OwnerTextMaxLength = 20000;
    public const int FieldMaxLength = 2000;
    public const int Sha256HexLength = 64;
    public const int StorageKeyMaxLength = 64;
    public const int FileNameMaxLength = 200;
    public const int TemplateKeyMaxLength = 50;
    public const int ExcerptMaxLength = 160;
}
