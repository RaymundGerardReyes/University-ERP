namespace Finance.Domain.Aggregates;

using SharedKernel.Domain.Primitives;
using System;

public sealed class ScholarshipScheme : AggregateRoot<Guid>
{
    public string SchemeCode { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Type { get; private set; } = string.Empty;
    public string DiscountType { get; private set; } = string.Empty;
    public decimal Value { get; private set; }
    public decimal MinGpaRequired { get; private set; }
    public string Sponsor { get; private set; } = string.Empty;
    public bool IsActive { get; private set; } = true;

    private ScholarshipScheme() { }

    private ScholarshipScheme(
        Guid id,
        string schemeCode,
        string name,
        string type,
        string discountType,
        decimal value,
        decimal minGpaRequired,
        string sponsor,
        bool isActive) : base(id)
    {
        SchemeCode = schemeCode.Trim();
        Name = name.Trim();
        Type = type.Trim();
        DiscountType = discountType.Trim();
        Value = value;
        MinGpaRequired = minGpaRequired;
        Sponsor = sponsor.Trim();
        IsActive = isActive;
    }

    public static Result<ScholarshipScheme> Create(
        string schemeCode,
        string name,
        string type,
        string discountType,
        decimal value,
        decimal minGpaRequired,
        string sponsor,
        bool isActive = true)
    {
        if (string.IsNullOrWhiteSpace(schemeCode) ||
            string.IsNullOrWhiteSpace(name) ||
            string.IsNullOrWhiteSpace(type) ||
            string.IsNullOrWhiteSpace(discountType) ||
            string.IsNullOrWhiteSpace(sponsor))
        {
            return Result<ScholarshipScheme>.Failure(new Error("Finance.InvalidScholarshipScheme", "Scheme code, name, type, discount type, and sponsor are required."));
        }

        if (value <= 0m)
            return Result<ScholarshipScheme>.Failure(new Error("Finance.InvalidAmount", "Scheme value must be greater than zero."));

        if (minGpaRequired < 0m)
            return Result<ScholarshipScheme>.Failure(new Error("Finance.InvalidGpa", "Minimum GPA required cannot be negative."));

        return Result<ScholarshipScheme>.Success(new ScholarshipScheme(
            Guid.NewGuid(),
            schemeCode,
            name,
            type,
            discountType,
            value,
            minGpaRequired,
            sponsor,
            isActive));
    }
}
