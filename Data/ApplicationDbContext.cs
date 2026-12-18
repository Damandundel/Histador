using Histador.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Histador.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<Feedback> Feedback => Set<Feedback>();
        public DbSet<Country> Countries => Set<Country>();
        public DbSet<Lesson> Lessons => Set<Lesson>();
        public DbSet<LessonCard> LessonCards => Set<LessonCard>();
        public DbSet<Question> Questions => Set<Question>();
        public DbSet<AnswerOption> AnswerOptions => Set<AnswerOption>();
        public DbSet<UserLessonProgress> UserLessonProgress => Set<UserLessonProgress>();
        public DbSet<ActiveQuiz> ActiveQuizzes => Set<ActiveQuiz>();
        public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<ApplicationUser>(user =>
            {
                user.Property(u => u.DisplayName).HasMaxLength(ApplicationUser.DisplayNameMaxLength).IsRequired();
                user.HasIndex(u => u.DisplayName).IsUnique();
                user.Property(u => u.PreferredLanguage).HasMaxLength(2).IsRequired();
                user.Property(u => u.Mmr).HasDefaultValue(ApplicationUser.StartingMmr);
            });

            builder.Entity<Country>(country =>
            {
                country.Property(c => c.Id).ValueGeneratedNever();
                country.Property(c => c.IsoNumeric).HasMaxLength(3).IsRequired();
                country.HasIndex(c => c.IsoNumeric).IsUnique();
                country.Property(c => c.IsoAlpha2).HasMaxLength(2).IsRequired();
                country.Property(c => c.NameEn).HasMaxLength(100).IsRequired();
                country.Property(c => c.NameBg).HasMaxLength(100).IsRequired();
                country.HasData(Seed.CountrySeed.All);
            });

            builder.Entity<Lesson>(lesson =>
            {
                lesson.Property(l => l.Slug).HasMaxLength(100).IsRequired();
                lesson.HasIndex(l => l.Slug).IsUnique();
                lesson.Property(l => l.TitleEn).HasMaxLength(200).IsRequired();
                lesson.Property(l => l.TitleBg).HasMaxLength(200);
                lesson.Property(l => l.SummaryEn).HasMaxLength(1000).IsRequired();
                lesson.Property(l => l.SummaryBg).HasMaxLength(1000);
                lesson.ToTable(t => t.HasCheckConstraint("CK_Lesson_WorldWeight",
                    $"[WorldWeight] BETWEEN {Lesson.MinWorldWeight} AND {Lesson.MaxWorldWeight}"));
                lesson.HasMany(l => l.Countries).WithMany().UsingEntity("LessonCountry");
                lesson.HasMany(l => l.Cards).WithOne().HasForeignKey(c => c.LessonId).OnDelete(DeleteBehavior.Cascade);
                lesson.HasMany(l => l.Questions).WithOne().HasForeignKey(q => q.LessonId).OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<LessonCard>(card =>
            {
                card.HasIndex(c => new { c.LessonId, c.Order });
                card.Property(c => c.ImageUrl).HasMaxLength(500);
                card.Property(c => c.BodyEn).IsRequired();
            });

            builder.Entity<Question>(question =>
            {
                question.Property(q => q.TextEn).HasMaxLength(500).IsRequired();
                question.Property(q => q.TextBg).HasMaxLength(500);
                question.HasMany(q => q.Options).WithOne().HasForeignKey(o => o.QuestionId).OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<AnswerOption>(option =>
            {
                option.Property(o => o.TextEn).HasMaxLength(200).IsRequired();
                option.Property(o => o.TextBg).HasMaxLength(200);
            });

            builder.Entity<UserLessonProgress>(progress =>
            {
                progress.HasKey(p => new { p.UserId, p.LessonId });
                progress.HasOne<ApplicationUser>().WithMany().HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
                progress.HasOne(p => p.Lesson).WithMany().HasForeignKey(p => p.LessonId).OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<ActiveQuiz>(quiz =>
            {
                quiz.HasKey(q => new { q.UserId, q.LessonId });
                quiz.Property(q => q.Answered).IsConcurrencyToken();
                quiz.HasOne<ApplicationUser>().WithMany().HasForeignKey(q => q.UserId).OnDelete(DeleteBehavior.Cascade);
                quiz.HasOne<Lesson>().WithMany().HasForeignKey(q => q.LessonId).OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<QuizAttempt>(attempt =>
            {
                attempt.HasIndex(a => new { a.UserId, a.LessonId });
                attempt.HasOne<ApplicationUser>().WithMany().HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Cascade);
                attempt.HasOne<Lesson>().WithMany().HasForeignKey(a => a.LessonId).OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<Feedback>(feedback =>
            {
                feedback.Property(f => f.Type).IsRequired();
                feedback.Property(f => f.Content).HasMaxLength(Models.Feedback.ContentMaxLength).IsRequired();
                feedback.Property(f => f.CreatedAt).IsRequired();
                feedback.HasIndex(f => f.CreatedAt);
            });
        }
    }
}
