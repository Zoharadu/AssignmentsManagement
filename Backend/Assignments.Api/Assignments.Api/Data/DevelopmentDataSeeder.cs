using Assignments.Api.Options;
using Assignments.Core.Entities;
using Assignments.Core.Time;
using Assignments.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Assignments.Api.Data;

public sealed class DevelopmentDataSeeder(
    AssignmentsDbContext dbContext,
    TimeProvider timeProvider,
    IOptions<SeedDataSettings> seedDataOptions,
    ILogger<DevelopmentDataSeeder> logger)
{
    private static readonly string[] RequiredTaskTypeNames = ["Personal", "Work", "Study"];

    private readonly SeedDataSettings _settings = seedDataOptions.Value;

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (!_settings.Enabled)
        {
            logger.LogInformation("Development seed data is disabled by configuration.");
            return;
        }

        var definitions = CreateDefinitions();
        var taskTypeIds = await GetTaskTypeIdsAsync(cancellationToken);
        var recognizedNames = definitions
            .SelectMany(definition => new[] { definition.Name, definition.LegacyName })
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var existingAssignments = await dbContext.Assignments
            .Where(assignment => recognizedNames.Contains(assignment.Name))
            .ToListAsync(cancellationToken);
        var existingNameSet = existingAssignments
            .Select(assignment => assignment.Name)
            .ToHashSet(StringComparer.Ordinal);
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var assignmentsToAdd = new List<Assignment>();
        var localizedAssignments = 0;

        foreach (var definition in definitions)
        {
            if (existingNameSet.Contains(definition.Name))
            {
                continue;
            }

            var legacyAssignment = existingAssignments.FirstOrDefault(
                assignment => assignment.Name == definition.LegacyName);

            if (legacyAssignment is not null)
            {
                legacyAssignment.UpdateDetails(
                    definition.Name,
                    legacyAssignment.StartDate,
                    legacyAssignment.TaskTypeId,
                    definition.Description,
                    legacyAssignment.IsRecurring,
                    utcNow);
                existingNameSet.Add(definition.Name);
                localizedAssignments++;
                continue;
            }

            assignmentsToAdd.Add(CreateAssignment(definition, taskTypeIds, utcNow));
            existingNameSet.Add(definition.Name);
        }

        if (assignmentsToAdd.Count == 0 && localizedAssignments == 0)
        {
            logger.LogInformation("Development seed data is already present.");
            return;
        }

        if (assignmentsToAdd.Count > 0)
        {
            dbContext.Assignments.AddRange(assignmentsToAdd);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Development seed data completed. AddedAssignments: {AddedAssignments}, " +
            "LocalizedAssignments: {LocalizedAssignments}.",
            assignmentsToAdd.Count,
            localizedAssignments);
    }

    private async Task<IReadOnlyDictionary<string, int>> GetTaskTypeIdsAsync(
        CancellationToken cancellationToken)
    {
        var taskTypes = await dbContext.TaskTypes
            .AsNoTracking()
            .Where(taskType => RequiredTaskTypeNames.Contains(taskType.Name))
            .Select(taskType => new { taskType.Name, taskType.Id })
            .ToListAsync(cancellationToken);
        var taskTypeIds = taskTypes.ToDictionary(
            taskType => taskType.Name,
            taskType => taskType.Id,
            StringComparer.OrdinalIgnoreCase);
        var missingTaskTypes = RequiredTaskTypeNames
            .Where(taskTypeName => !taskTypeIds.ContainsKey(taskTypeName))
            .ToArray();

        if (missingTaskTypes.Length > 0)
        {
            throw new InvalidOperationException(
                $"Development seed data requires task types: {string.Join(", ", missingTaskTypes)}.");
        }

        return taskTypeIds;
    }

    private static Assignment CreateAssignment(
        AssignmentSeedDefinition definition,
        IReadOnlyDictionary<string, int> taskTypeIds,
        DateTime utcNow)
    {
        var assignment = new Assignment(
            definition.Name,
            IsraelBusinessDate.FromUtc(utcNow).AddDays(definition.StartDayOffset),
            taskTypeIds[definition.TaskTypeName],
            utcNow.AddDays(-definition.CreatedDaysAgo),
            definition.Description,
            definition.IsRecurring);

        if (definition.CompletedDaysAgo is int completedDaysAgo)
        {
            assignment.MarkCompleted(utcNow.AddDays(-completedDaysAgo));
        }

        if (definition.ArchivedDaysAgo is int archivedDaysAgo)
        {
            assignment.Archive(utcNow.AddDays(-archivedDaysAgo));
        }

        if (definition.RestoredDaysAgo is int restoredDaysAgo)
        {
            assignment.Restore(utcNow.AddDays(-restoredDaysAgo));
        }

        return assignment;
    }

    private static AssignmentSeedDefinition[] CreateDefinitions()
    {
        return
        [
            new(
                "קביעת בדיקת בריאות שנתית",
                "Demo - Schedule annual health check",
                "Personal",
                -2,
                10,
                "לתאם בדיקה שגרתית ולהכין מראש רשימת שאלות לרופא.",
                false),
            new(
                "תכנון ארוחות לשבוע",
                "Demo - Plan weekly meals",
                "Personal",
                1,
                3,
                "להכין תפריט מאוזן ורשימת קניות לשבוע הקרוב.",
                true),
            new(
                "ניקיון הבית בסוף השבוע",
                "Demo - Complete weekend home cleaning",
                "Personal",
                -5,
                12,
                "לנקות את המטבח, הסלון ופינת העבודה.",
                true,
                CompletedDaysAgo: 2),
            new(
                "חידוש השאלת ספרים מהספרייה",
                "Demo - Renew library books",
                "Personal",
                -10,
                14,
                null,
                false,
                CompletedDaysAgo: 0),
            new(
                "סידור מסמכי המס מהשנה שעברה",
                "Demo - Organize last year's tax documents",
                "Personal",
                -50,
                70,
                "למיין קבלות ודוחות לתיקיות מסודרות לפי נושא.",
                false,
                CompletedDaysAgo: 35,
                ArchivedDaysAgo: 25),
            new(
                "מסירת בגדים שאינם בשימוש",
                "Demo - Donate unused clothes",
                "Personal",
                -30,
                45,
                null,
                false,
                ArchivedDaysAgo: 10),
            new(
                "שחזור גיבוי התמונות המשפחתיות",
                "Demo - Restore family photo backup",
                "Personal",
                -40,
                60,
                "לוודא שהגיבוי שוחזר במלואו ולשמור אותו זמין לעיון.",
                false,
                CompletedDaysAgo: 20,
                ArchivedDaysAgo: 12,
                RestoredDaysAgo: 2),
            new(
                "הכנת סדר יום לפגישת פתיחת הפרויקט",
                "Demo - Prepare project kickoff agenda",
                "Work",
                5,
                4,
                "לרכז מטרות, תחומי אחריות, אבני דרך ושאלות פתוחות.",
                false),
            new(
                "סקירת סדרי העדיפויות של הצוות",
                "Demo - Review team priorities",
                "Work",
                -3,
                8,
                null,
                true),
            new(
                "הגשת דוח ההוצאות החודשי",
                "Demo - Submit monthly expense report",
                "Work",
                -8,
                15,
                "לצרף קבלות ולבדוק שכל הוצאה משויכת לקטגוריה המתאימה.",
                true,
                CompletedDaysAgo: 1),
            new(
                "סיכום ישיבת הרטרוספקטיבה",
                "Demo - Finalize sprint retrospective notes",
                "Work",
                -9,
                18,
                "לסכם משימות המשך ולהגדיר אחראים לביצוע.",
                true,
                CompletedDaysAgo: 7),
            new(
                "פרסום דוח הביצועים הרבעוני",
                "Demo - Publish quarterly performance report",
                "Work",
                -40,
                55,
                "להפיץ את הדוח המאושר לבעלי העניין במחלקה.",
                true,
                CompletedDaysAgo: 25,
                ArchivedDaysAgo: 15),
            new(
                "העברת תיעוד מיושן לארכיון",
                "Demo - Retire obsolete documentation",
                "Work",
                -20,
                35,
                "להעביר מסמכי תהליך שאינם עדכניים לארכיון.",
                false,
                ArchivedDaysAgo: 5),
            new(
                "תיאום פגישת עדכון עם בעלי עניין",
                "Demo - Schedule stakeholder sync",
                "Work",
                14,
                2,
                "לתאם מועד ולהכין עדכון התקדמות קצר וממוקד.",
                true),
            new(
                "קריאת פרק בנושא מערכות מבוזרות",
                "Demo - Read distributed systems chapter",
                "Study",
                3,
                5,
                "לקרוא את הפרק ולסכם את מודלי העקביות המרכזיים.",
                false),
            new(
                "תרגול אוצר מילים בספרדית",
                "Demo - Practice Spanish vocabulary",
                "Study",
                -1,
                9,
                null,
                true),
            new(
                "פתרון תרגילי נרמול מסדי נתונים",
                "Demo - Complete database normalization exercises",
                "Study",
                -6,
                16,
                "לפתור תרגילים בנושאי צורות נורמליות ראשונה עד שלישית.",
                false,
                CompletedDaysAgo: 3),
            new(
                "צפייה בהרצאה על ארכיטקטורת ענן",
                "Demo - Watch cloud architecture lecture",
                "Study",
                -8,
                20,
                null,
                true,
                CompletedDaysAgo: 6),
            new(
                "הגשת מטלה באלגוריתמים",
                "Demo - Submit algorithms assignment",
                "Study",
                -55,
                75,
                "לעבור על הפתרון הסופי ולוודא שהתקבל אישור הגשה.",
                false,
                CompletedDaysAgo: 40,
                ArchivedDaysAgo: 25),
            new(
                "ארכוב סיכומי הסמסטר הקודם",
                "Demo - Archive last semester notes",
                "Study",
                -50,
                65,
                null,
                false,
                ArchivedDaysAgo: 20)
        ];
    }

    private sealed record AssignmentSeedDefinition(
        string Name,
        string LegacyName,
        string TaskTypeName,
        int StartDayOffset,
        int CreatedDaysAgo,
        string? Description,
        bool IsRecurring,
        int? CompletedDaysAgo = null,
        int? ArchivedDaysAgo = null,
        int? RestoredDaysAgo = null);
}
