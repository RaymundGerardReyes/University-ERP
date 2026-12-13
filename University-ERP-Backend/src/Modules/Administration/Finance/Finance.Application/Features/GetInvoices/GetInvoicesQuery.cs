namespace Finance.Application.Features.GetInvoices;

using MediatR;
using SharedKernel.Domain.Primitives;
using System;
using System.Collections.Generic;

public record GetInvoicesQuery(string? TermId = null) : IRequest<Result<IReadOnlyList<InvoiceDto>>>;

public record InvoiceDto(
    string InvoiceId,
    string StudentId,
    string TermId,
    decimal AmountDue,
    decimal AmountPaid,
    string DueDate,
    string Status,
    string Description,
    DateTime IssuedOnUtc);
