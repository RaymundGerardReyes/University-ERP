namespace MessCanteen.Domain.Aggregates;

using System;
using SharedKernel.Domain.Primitives;

public sealed class MealReservation : AggregateRoot<Guid>
{
    public Guid StudentId { get; private set; }
    public Guid MealPlanId { get; private set; }
    public DateTime ReservationDate { get; private set; }
    public string Status { get; private set; } = string.Empty;
    public DateTime CreatedOnUtc { get; private set; }

    private MealReservation() { }

    private MealReservation(Guid id, Guid studentId, Guid mealPlanId, DateTime reservationDate) : base(id)
    {
        StudentId = studentId;
        MealPlanId = mealPlanId;
        ReservationDate = reservationDate;
        Status = "Reserved";
        CreatedOnUtc = DateTime.UtcNow;
    }

    public static Result<MealReservation> Reserve(Guid studentId, Guid mealPlanId, DateTime reservationDate)
    {
        if (studentId == Guid.Empty)
        {
            return Result<MealReservation>.Failure(new Error("MessCanteen.InvalidStudent", "Student ID is required."));
        }

        if (mealPlanId == Guid.Empty)
        {
            return Result<MealReservation>.Failure(new Error("MessCanteen.InvalidMealPlan", "Meal plan ID is required."));
        }

        return Result<MealReservation>.Success(new MealReservation(Guid.NewGuid(), studentId, mealPlanId, reservationDate));
    }
}
