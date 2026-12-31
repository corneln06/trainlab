using FluentValidation;

using TrainLab.Modules.Planning.Steps;

namespace TrainLab.Modules.Planning.Workouts;

public sealed class PlannedWorkoutRequestValidator : AbstractValidator<PlannedWorkoutRequest>
{
    public PlannedWorkoutRequestValidator()
    {
        RuleFor(r => r.Sport)
            .Must(s => PlannedSports.All.Contains(s))
            .WithMessage("Sport must be Running, Cycling, Swimming, Multisport, Training or Rest.");

        RuleFor(r => r.Title).NotEmpty().MaximumLength(120);
        RuleFor(r => r.Description).MaximumLength(2000);
        RuleFor(r => r.Intensity).IsInEnum();

        // A rest day is Sport "Rest" with intensity Rest and nothing to do.
        RuleFor(r => r.Intensity)
            .Equal(Intensity.Rest).When(r => r.Sport == PlannedSports.Rest)
            .WithMessage("A rest day has intensity Rest.");
        RuleFor(r => r.Intensity)
            .NotEqual(Intensity.Rest).When(r => r.Sport != PlannedSports.Rest)
            .WithMessage("Intensity Rest is only for rest days (sport Rest).");
        RuleFor(r => r.Steps)
            .Must(s => s is not { Count: > 0 }).When(r => r.Sport == PlannedSports.Rest)
            .WithMessage("A rest day has no steps.");

        // Keep the calendar sane: about two years back (history) and one year ahead.
        RuleFor(r => r.Date)
            .InclusiveBetween(DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-2), DateOnly.FromDateTime(DateTime.UtcNow).AddYears(1))
            .WithMessage("The date must be within two years back and one year ahead.");

        RuleFor(r => r).Custom((request, context) =>
        {
            foreach (var error in StepRules.Validate(request.Steps ?? [], request.Sport))
                context.AddFailure("Steps", error);
        });
    }
}