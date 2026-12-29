using ItemAuthoring.Domain.Identity;
using ItemAuthoring.Domain.Items;
using ItemAuthoring.Domain.Exams;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ItemAuthoring.Infrastructure.Persistence;

/// <summary>
/// Το δελτίο ερωτήσεων-δειγμάτων που χρησιμοποιείται για το Greek Lyceum demo και το benchmark.
/// </summary>
/// <remarks>
/// Όλες οι ερωτήσεις είναι ελληνικό περιεχόμενο για τα μαθήματα Αρχαία Λογοτεχνία και Ιστορία
/// των τάξεων Α', Β' και Γ' Λυκείου. Το bank καλύπτει όλους τους τύπους ερωτήσεων και
/// παρέχει επαναλήψιμο εκπαιδευτικό/μετρικό δείγμα για REST και GraphQL.
/// </remarks>
public sealed partial class DatabaseSeeder
{
    private enum SampleKind
    {
        SingleResponse,
        MultipleResponse,
        EitherOr,
        Essay,
    }

    private sealed record SampleAnswer(string Text, bool IsCorrect, string? Feedback = null);

    private sealed record SampleQuestion(
        string Subject,
        string Topic,
        SampleKind Kind,
        string Stem,
        DifficultyLevel Difficulty,
        int Score,
        string[] Tags,
        SampleAnswer[]? Answers = null,
        bool AssertionIsTrue = false,
        string? Rubric = null,
        int MinimumWords = 0,
        int MaximumWords = 0,
        string? ModelAnswer = null);

    private static readonly SampleQuestion[] Questions =
    [
        new("Αρχαία Λογοτεχνία", "Α' Λυκείου", SampleKind.SingleResponse,
            "Ποιο είναι το κύριο είδος της Οδύσσειας;",
            DifficultyLevel.Easy, 2, ["επικό"],
            [
                new("Έπος", true, "Η Οδύσσεια είναι επικό ποίημα."),
                new("Τραγωδία", false),
                new("Κωμωδία", false),
                new("Διήγημα", false),
            ]),
        new("Αρχαία Λογοτεχνία", "Α' Λυκείου", SampleKind.MultipleResponse,
            "Ποια στοιχεία χαρακτηρίζουν το ομηρικό έπος;",
            DifficultyLevel.Medium, 3, ["Ομηρος", "έπος"],
            [
                new("Ηρωική θεματολογία", true),
                new("Αφηγητής που παρεμβαίνει στην ιστορία", true),
                new("Αττικό δραματικό ύφος", false),
                new("Μουσική σημειογραφία", false),
            ]),
        new("Αρχαία Λογοτεχνία", "Α' Λυκείου", SampleKind.EitherOr,
            "Η Ιλιάδα αφηγείται ολόκληρη τη διάρκεια του Τρωικού Πολέμου.",
            DifficultyLevel.Medium, 1, ["Όμηρος"], AssertionIsTrue: false),
        new("Αρχαία Λογοτεχνία", "Α' Λυκείου", SampleKind.Essay,
            "Να εξηγήσετε τον ρόλο των θεών στην Οδύσσεια και τη σχέση τους με τον Οδυσσέα.",
            DifficultyLevel.Hard, 5, ["Όμηρος", "θεοί"],
            Rubric: "Να αναφερθούν η θεϊκή παρέμβαση, η προστασία της Αθηνάς, ο ρόλος του Ποσειδώνα "
                + "και η έννοια της μοιραίας προορισμένης πορείας.",
            MinimumWords: 120,
            MaximumWords: 350,
            ModelAnswer: "Οι θεοί βοηθούν ή εμποδίζουν τον ήρωα σύμφωνα με τις σχέσεις και τις "
                + "πολιτικές που αναπτύσσονται στην αφήγηση. Η Αθηνά υπερασπίζεται τον Οδυσσέα, "
                + "ενώ ο Ποσειδώνας τον τιμωρεί για την τύφλωση του Πολύφημου."),

        new("Αρχαία Λογοτεχνία", "Β' Λυκείου", SampleKind.SingleResponse,
            "Σε ποιο είδος ανήκει ο Αντιγόνη του Σοφοκλή;",
            DifficultyLevel.Easy, 2, ["τραγωδία", "Σοφοκλης"],
            [
                new("Τραγωδία", true),
                new("Κωμωδία", false),
                new("Επιτάφιος λόγος", false),
                new("Σάτιρα", false),
            ]),
        new("Αρχαία Λογοτεχνία", "Β' Λυκείου", SampleKind.MultipleResponse,
            "Ποια θέματα αναδεικνύονται στην Αντιγόνη;",
            DifficultyLevel.Hard, 3, ["Σοφοκλης", "δράμα"],
            [
                new("Σύγκρουση θείου και ανθρώπινου νόμου", true),
                new("Δικαιοσύνη και εξουσία", true),
                new("Οικονομική ανάπτυξη των πόλεων", false),
                new("Ανακάλυψη του νέου κόσμου", false),
            ]),
        new("Αρχαία Λογοτεχνία", "Β' Λυκείου", SampleKind.EitherOr,
            "Ο Χορός στην αρχαία τραγωδία δεν έχει ποτέ σχέση με τη δράση.",
            DifficultyLevel.Medium, 1, ["χορός"], AssertionIsTrue: false),
        new("Αρχαία Λογοτεχνία", "Β' Λυκείου", SampleKind.Essay,
            "Να συγκρίνετε την Αντιγόνη με τον Κρέοντα ως προς τον τρόπο άσκησης της εξουσίας.",
            DifficultyLevel.VeryHard, 5, ["Σοφοκλης", "εξουσία"],
            Rubric: "Να αναλυθούν οι αντιλήψεις της Αντιγόνης και του Κρέοντα για νόμο και καθήκον, "
                + "η έννοια της υπέρβασης και οι συνέπειες της αυταρχικής εξουσίας.",
            MinimumWords: 150,
            MaximumWords: 400,
            ModelAnswer: "Η Αντιγόνη θεωρεί υπέρτερο τον άγραφο θείο νόμο και πράττει σύμφωνα με "
                + "το καθήκον. Ο Κρέοντας θεμελιώνει την εξουσία του στο νόμο της πόλης και την "
                + "αυστηρή υπακοή. Η σύγκρουση τους οδηγεί σε τραγικές συνέπειες."),

        new("Αρχαία Λογοτεχνία", "Γ' Λυκείου", SampleKind.SingleResponse,
            "Ποιος αθηναίος ρήτορας είναι γνωστός για τον λόγο «Περί του στεφάνου»;",
            DifficultyLevel.Medium, 2, ["ρητορεία", "Δημοσθενης"],
            [
                new("Δημοσθένης", true),
                new("Πλάτων", false),
                new("Αριστοτέλης", false),
                new("Θουκυδίδης", false),
            ]),
        new("Αρχαία Λογοτεχνία", "Γ' Λυκείου", SampleKind.MultipleResponse,
            "Ποια χαρακτηριστικά αναζητά ένας πολίτης στον αττικό ρητορικό λόγο;",
            DifficultyLevel.Hard, 3, ["ρητορεία", "λόγος"],
            [
                new("Πειστικότητα", true),
                new("Σαφήνεια", true),
                new("Τήρηση της λογικής δομής", true),
                new("Αποκλειστικά ποιητική γλώσσα", false),
            ]),
        new("Αρχαία Λογοτεχνία", "Γ' Λυκείου", SampleKind.EitherOr,
            "Ο αττικός ρητορικός λόγος είχε αποκλειστικά εφημεριδογραφικό χαρακτήρα.",
            DifficultyLevel.Medium, 1, ["ρητορεία"], AssertionIsTrue: false),
        new("Αρχαία Λογοτεχνία", "Γ' Λυκείου", SampleKind.Essay,
            "Να αναλύσετε τη σχέση ανάμεσα στη ρητορική τέχνη και την πολιτική ευθύνη.",
            DifficultyLevel.VeryHard, 5, ["ρητορεία", "πόλη"],
            Rubric: "Να εξεταστούν η πειθώ, η προσωπική ευθύνη, η δημόσια επιχειρηματολογία και "
                + "οι κίνδυνοι της χειραγώγησης.",
            MinimumWords: 150,
            MaximumWords: 400,
            ModelAnswer: "Η ρητορική υποστηρίζει την επιχειρηματολογία και την συμμετοχή στην "
                + "πόλη, αλλά δεν είναι ουδέτερη: ο ομιλητής έχει ηθική ευθύνη για την αξιοπιστία "
                + "και τα αποτελέσματα του λόγου."),

        new("Ιστορία", "Α' Λυκείου", SampleKind.SingleResponse,
            "Ποιος ήταν ο διοικητής των Λακεδαιμονίων στη μάχη των Θερμοπυλών;",
            DifficultyLevel.Medium, 2, ["περσικοί πόλεμοι"],
            [
                new("Λεωνίδας", true),
                new("Θεμιστοκλής", false),
                new("Περικλής", false),
                new("Κίμων", false),
            ]),
        new("Ιστορία", "Α' Λυκείου", SampleKind.MultipleResponse,
            "Ποια γεγονότα σχετίζονται με τους Περσικούς Πολέμους;",
            DifficultyLevel.Medium, 3, ["περσικοί πόλεμοι"],
            [
                new("Η μάχη του Μαραθώνα", true),
                new("Η ναυμαχία της Σαλαμίνας", true),
                new("Η μάχη της Χαιρώνειας", false),
                new("Ο Πελοποννησιακός Πόλεμος", false),
            ]),
        new("Ιστορία", "Α' Λυκείου", SampleKind.EitherOr,
            "Η Δημοκρατία στην Αθήνα επέτρεπε τη συμμετοχή όλων των κατοίκων στην Εκκλησία του Δήμου.",
            DifficultyLevel.Easy, 1, ["αθηναϊκή δημοκρατία"], AssertionIsTrue: false),
        new("Ιστορία", "Α' Λυκείου", SampleKind.Essay,
            "Να παρουσιάσετε τους θεσμούς της αθηναϊκής δημοκρατίας και τη λειτουργία της συμμετοχής.",
            DifficultyLevel.Hard, 5, ["αθηναϊκή δημοκρατία", "θεσμοί"],
            Rubric: "Να αναφερθούν η Εκκλησία του Δήμου, η Βουλή των Πεντακοσίων, τα δικαστήρια "
                + "και οι περιορισμοί της ιθαγένειας.",
            MinimumWords: 120,
            MaximumWords: 350,
            ModelAnswer: "Η Εκκλησία αποφάσιζε για ζητήματα της πόλης, η Βουλή προετοίμαζε τις "
                + "αποφάσεις και τα δικαστήρια μετέφεραν την δικαστική εξουσία σε πολίτες. "
                + "Η συμμετοχή περιοριζόταν σε ελεύθερους άνδρες Αθηναίους πολίτες."),

        new("Ιστορία", "Β' Λυκείου", SampleKind.SingleResponse,
            "Με ποια συνθήκη ολοκληρώθηκε ουσιαστικά ο Α΄ Παγκόσμιος Πόλεμος;",
            DifficultyLevel.Medium, 2, ["Α΄ Παγκόσμιος Πόλεμος"],
            [
                new("Συνθήκη των Βερσαλλιών", true),
                new("Συνθήκη του Κορράς", false),
                new("Συνθήκη της Βιέννης", false),
                new("Συνθήκη της Λισσαβώνας", false),
            ]),
        new("Ιστορία", "Β' Λυκείου", SampleKind.MultipleResponse,
            "Ποιοι παράγοντες συνέβαλαν στην έξαρση του ελληνικού εθνικού κινήματος;",
            DifficultyLevel.Hard, 3, ["Ελληνική Επανάσταση"],
            [
                new("Διαφωτισμός και φιλελληνισμός", true),
                new("Ευρωπαϊκή πολιτική ισορροπίας", true),
                new("Η ένταξη όλων των Βαλκανίων σε κοινή ομοσπονδία", false),
                new("Η κατάργηση των διπλωματικών σχέσεων", false),
            ]),
        new("Ιστορία", "Β' Λυκείου", SampleKind.EitherOr,
            "Η Μικρασιατική Καταστροφή σχετίζεται με την κατάρρευση του ελληνικού μετώματος στη Μικρά Ασία.",
            DifficultyLevel.Easy, 1, ["Μικρασιατική Καταστροφή"], AssertionIsTrue: true),
        new("Ιστορία", "Β' Λυκείου", SampleKind.Essay,
            "Να εξηγήσετε τις πολιτικές και κοινωνικές συνέπειες της προσφυγικής εγκατάστασης στην Ελλάδα.",
            DifficultyLevel.VeryHard, 5, ["πρόσφυγες", "Μεσοπόλεμος"],
            Rubric: "Να εξεταστούν η εγκατάσταση, η αγροτική μεταρρύθμιση, η κοινωνική ένταξη, "
                + "οι πολιτικές αντιστάσεις και οι δημογραφικές αλλαγές.",
            MinimumWords: 150,
            MaximumWords: 400,
            ModelAnswer: "Η εγκατάσταση των προσφύγων άλλαξε τις δημογραφικές αναλογίες και "
                + "υλοποίησε νέα δίκτυα κατοικίας. Παράλληλα, προκλήθηκαν κοινωνικές εντάσεις "
                + "και πολιτικές αντιπαραθέσεις, αλλά δημιουργήθηκε σημαντική ωριμότητα και ανάπτυξη."),

        new("Ιστορία", "Γ' Λυκείου", SampleKind.SingleResponse,
            "Ποιος στρατιωτικός οργανισμός ήταν η κυρίαρχη δύναμη της Δύσης στον Ψυχρό Πόλεμο;",
            DifficultyLevel.Hard, 2, ["Ψυχρός πόλεμος"],
            [
                new("ΝΑΤΟ", true),
                new("Σύμφωνο της Βαρσοβίας", false),
                new("Κίνημα των Αδεσμεύτων", false),
                new("ΟΑΣΕ", false),
            ]),
        new("Ιστορία", "Γ' Λυκείου", SampleKind.MultipleResponse,
            "Ποια όργανα σχετίζονται με την ευρωπαϊκή ενοποίηση;",
            DifficultyLevel.Medium, 3, ["Ευρωπαϊκή Ένωση"],
            [
                new("Ευρωπαϊκή Επιτροπή", true),
                new("Ευρωπαϊκό Συμβούλιο", true),
                new("ΝΑΤΟ", false),
                new("ΟΗΕ", false),
            ]),
        new("Ιστορία", "Γ' Λυκείου", SampleKind.EitherOr,
            "Η αποαποικιοποίηση συνδέεται με τη διάλυση των αυτοκρατορικών αποικιακών συστημάτων.",
            DifficultyLevel.Medium, 1, ["αποαποικιοποίηση"], AssertionIsTrue: true),
        new("Ιστορία", "Γ' Λυκείου", SampleKind.Essay,
            "Να αναλύσετε τις αιτίες και τις συνέπειες της πτώσης του Ανατολικού Μπλοκ.",
            DifficultyLevel.VeryHard, 5, ["Ψυχρός πόλεμος", "μεταπολιτευτική Ευρώπη"],
            Rubric: "Να εξεταστούν η οικονομική κρίση, οι εσωτερικά κινήματα, η πολιτική μεταρρύθμιση "
                + "και η επανασύνδεση της Ευρώπης.",
            MinimumWords: 150,
            MaximumWords: 400,
            ModelAnswer: "Η οικονομική αδυναμία του σοσιαλιστικού συστήματος, οι εθνικές κινητοποιήσεις "
                + "και οι μεταρρυθμίσεις διευκόλυναν την διάλυση του Ανατολικού Μπλοκ. "
                + "Ακολούθησαν δημοκρατικές μεταβάσεις, οικονομικά σοκ και νέα ευρωπαϊκή τάξη."),
    ];

    private async Task SeedSampleContentAsync(CancellationToken cancellationToken)
    {
        var administratorEmail = EmailAddress.Create(_options.AdministratorEmail).Normalized;
        var author = await context.Users
            .FirstAsync(user => user.Email.Normalized == administratorEmail, cancellationToken);

        if (!await context.Items.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            var categories = await SeedCategoriesAsync(cancellationToken);
            var tags = await SeedTagsAsync(cancellationToken);

            for (var index = 0; index < _options.SampleItemCount; index++)
            {
                var question = Questions[index % Questions.Length];
                var item = CreateItem(question, categories[(question.Subject, question.Topic)], author.Id);
                item.ReplaceTags(question.Tags.Select(tag => tags[tag]).ToList());
                PromoteToPublished(item, index);
                context.Items.Add(item);
            }

            await context.SaveChangesAsync(cancellationToken);
            logger.LogInformation(
                "Seeded {Count} Greek Lyceum sample items from {Distinct} authored questions.",
                _options.SampleItemCount,
                Math.Min(_options.SampleItemCount, Questions.Length));
        }

        await SeedExamsAsync(author.Id, cancellationToken);
    }

    private async Task SeedExamsAsync(UserId ownerId, CancellationToken cancellationToken)
    {
        var categories = await context.Categories
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        var publishedItems = await context.Items
            .AsNoTracking()
            .Where(item => item.Status == ItemStatus.Published)
            .ToListAsync(cancellationToken);
        var existingExams = await context.Exams
            .IgnoreQueryFilters()
            .ToListAsync(cancellationToken);

        var examSpecs = new[]
        {
            new { Title = "Αρχαία Λογοτεχνία Α' Λυκείου", Subject = "Αρχαία Λογοτεχνία", Topic = "Α' Λυκείου", Limit = 8, Status = ExamStatus.Draft },
            new { Title = "Αρχαία Λογοτεχνία Γ' Λυκείου", Subject = "Αρχαία Λογοτεχνία", Topic = "Γ' Λυκείου", Limit = 8, Status = ExamStatus.Published },
            new { Title = "Ιστορία Β' Λυκείου", Subject = "Ιστορία", Topic = "Β' Λυκείου", Limit = 8, Status = ExamStatus.Archived },
            new { Title = "Ιστορία Γ' Λυκείου", Subject = "Ιστορία", Topic = "Γ' Λυκείου", Limit = 8, Status = ExamStatus.Published },
        };

        foreach (var spec in examSpecs)
        {
            var subject = categories.FirstOrDefault(category => category.Name.Value == spec.Subject);
            if (subject is null)
            {
                continue;
            }

            var leafIds = categories
                .Where(category =>
                    category.ParentCategoryId == subject.Id &&
                    category.Name.Value == spec.Topic)
                .Select(category => category.Id)
                .ToHashSet();

            var selected = publishedItems
                .Where(item => leafIds.Contains(item.CategoryId))
                .Take(spec.Limit)
                .ToList();

            if (selected.Count == 0)
            {
                continue;
            }

            var exam = existingExams.FirstOrDefault(existing => existing.Title.Value == spec.Title);
            if (exam is null)
            {
                exam = Exam.Create(
                    ExamTitle.Create(spec.Title),
                    $"Διαγνωστικό/αξιολογητικό διαγώνισμα για το μάθημα {spec.Subject}.",
                    60,
                    60,
                    ownerId);
                var section = exam.AddSection("Θέματα", "Απαντήστε σε όλα τα ερωτήματα.");

                foreach (var item in selected)
                {
                    exam.AddItem(section.Id, item.Id);
                }

                context.Exams.Add(exam);
            }

            ApplySeedStatus(exam, spec.Status, DateTimeOffset.UtcNow);
        }

        await context.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seeded Greek Lyceum sample examinations.");
    }

    private static void ApplySeedStatus(Exam exam, ExamStatus status, DateTimeOffset publishedAtUtc)
    {
        if (exam.Status == status)
        {
            return;
        }

        if (status == ExamStatus.Draft)
        {
            exam.ReturnToDraft();
            return;
        }

        if (status == ExamStatus.Published)
        {
            if (exam.Status == ExamStatus.Archived)
            {
                exam.ReturnToDraft();
            }

            if (exam.Status == ExamStatus.Draft)
            {
                exam.Publish(publishedAtUtc);
            }
            return;
        }

        if (exam.Status == ExamStatus.Published)
        {
            exam.Archive();
            return;
        }

        if (exam.Status == ExamStatus.Draft)
        {
            exam.Publish(publishedAtUtc);
            exam.Archive();
        }
    }

    private async Task<Dictionary<(string Subject, string Topic), CategoryId>> SeedCategoriesAsync(
        CancellationToken cancellationToken)
    {
        var leaves = new Dictionary<(string, string), CategoryId>();

        foreach (var subjectName in Questions.Select(question => question.Subject).Distinct())
        {
            var subject = Category.Create(
                CategoryName.Create(subjectName),
                $"Περιεχόμενο αξιολόγησης για το μάθημα {subjectName}.");
            context.Categories.Add(subject);

            var topicNames = Questions
                .Where(question => question.Subject == subjectName)
                .Select(question => question.Topic)
                .Distinct();

            foreach (var topicName in topicNames)
            {
                var topic = Category.Create(
                    CategoryName.Create(topicName),
                    $"{topicName} - {subjectName}.",
                    subject.Id);
                context.Categories.Add(topic);
                leaves.Add((subjectName, topicName), topic.Id);
            }
        }
        await context.SaveChangesAsync(cancellationToken);
        return leaves;
    }

    private async Task<Dictionary<string, TagId>> SeedTagsAsync(CancellationToken cancellationToken)
    {
        var labels = Questions.SelectMany(question => question.Tags).Distinct().Order().ToList();
        var tags = labels.ToDictionary(label => label, label => Tag.Create(TagName.Create(label)));
        context.Tags.AddRange(tags.Values);
        await context.SaveChangesAsync(cancellationToken);
        return tags.ToDictionary(entry => entry.Key, entry => entry.Value.Id);
    }

    private static Item CreateItem(SampleQuestion question, CategoryId category, UserId author)
    {
        var stem = ItemStem.Create(question.Stem);
        var score = Points.Create(question.Score);

        return question.Kind switch
        {
            SampleKind.SingleResponse => SingleResponseItem.Create(
                stem, question.Difficulty, category, score, author, ToOptions(question.Answers!)),

            SampleKind.MultipleResponse => MultipleResponseItem.Create(
                stem, question.Difficulty, category, score, author, ToOptions(question.Answers!)),

            SampleKind.EitherOr => EitherOrItem.Create(
                stem, question.Difficulty, category, score, author, "Σωστό", "Λάθος",
                question.AssertionIsTrue),

            _ => EssayItem.Create(
                stem,
                question.Difficulty,
                category,
                score,
                author,
                EssayRubric.Create(question.Rubric, question.MinimumWords, question.MaximumWords),
                question.ModelAnswer),
        };
    }

    private static List<ItemOption> ToOptions(SampleAnswer[] answers)
        => [.. answers.Select((answer, position) =>
            ItemOption.Create(answer.Text, answer.IsCorrect, position, answer.Feedback))];

    private static void PromoteToPublished(Item item, int index)
    {
        switch (index % 8)
        {
            case 0:
                return;

            case 1:
                item.SubmitForReview();
                return;

            case 2:
                item.SubmitForReview();
                item.Approve();
                return;

            default:
                item.SubmitForReview();
                item.Approve();
                item.Publish(DateTimeOffset.UtcNow);
                return;
        }
    }
}
