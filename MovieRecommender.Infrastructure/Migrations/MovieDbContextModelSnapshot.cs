using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using MovieRecommender.Infrastructure.Data;

#nullable disable

namespace MovieRecommender.Infrastructure.Migrations;

[DbContext(typeof(MovieDbContext))]
partial class MovieDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder)
    {
#pragma warning disable 612, 618
        modelBuilder.HasAnnotation("ProductVersion", "8.0.8");

        modelBuilder.Entity("MovieRecommender.Core.Entities.Movie", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<string>("Cast").IsRequired().HasColumnType("TEXT");
            b.Property<DateTime>("CreatedAt").HasColumnType("TEXT");
            b.Property<string>("Description").IsRequired().HasMaxLength(2000).HasColumnType("TEXT");
            b.Property<string>("Director").IsRequired().HasColumnType("TEXT");
            b.Property<string>("EmbeddingId").HasColumnType("TEXT");
            b.Property<string>("Genre").IsRequired().HasMaxLength(200).HasColumnType("TEXT");
            b.Property<double>("ImdbRating").HasColumnType("REAL");
            b.Property<string>("Language").IsRequired().HasColumnType("TEXT");
            b.Property<string>("PosterUrl").IsRequired().HasColumnType("TEXT");
            b.Property<int>("ReleaseYear").HasColumnType("INTEGER");
            b.Property<string>("Title").IsRequired().HasMaxLength(300).HasColumnType("TEXT");
            b.HasKey("Id");
            b.HasIndex("Title");
            b.HasIndex("EmbeddingId").IsUnique().HasFilter("[EmbeddingId] IS NOT NULL");
            b.ToTable("Movies");
        });

        modelBuilder.Entity("MovieRecommender.Core.Entities.User", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<DateTime>("CreatedAt").HasColumnType("TEXT");
            b.Property<string>("Email").IsRequired().HasMaxLength(200).HasColumnType("TEXT");
            b.Property<string>("Name").IsRequired().HasColumnType("TEXT");
            b.HasKey("Id");
            b.HasIndex("Email").IsUnique();
            b.ToTable("Users");
        });

        modelBuilder.Entity("MovieRecommender.Core.Entities.WatchHistory", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<bool>("Completed").HasColumnType("INTEGER");
            b.Property<int>("MovieId").HasColumnType("INTEGER");
            b.Property<int>("UserRating").HasColumnType("INTEGER");
            b.Property<int>("UserId").HasColumnType("INTEGER");
            b.Property<DateTime>("WatchedAt").HasColumnType("TEXT");
            b.HasKey("Id");
            b.HasIndex("MovieId");
            b.HasIndex("UserId", "MovieId");
            b.ToTable("WatchHistories");
        });

        modelBuilder.Entity("MovieRecommender.Core.Entities.WatchHistory", b =>
        {
            b.HasOne("MovieRecommender.Core.Entities.Movie", "Movie")
                .WithMany("WatchHistories")
                .HasForeignKey("MovieId")
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired();
            b.HasOne("MovieRecommender.Core.Entities.User", "User")
                .WithMany("WatchHistories")
                .HasForeignKey("UserId")
                .OnDelete(DeleteBehavior.Cascade)
                .IsRequired();
            b.Navigation("Movie");
            b.Navigation("User");
        });

        modelBuilder.Entity("MovieRecommender.Core.Entities.Movie", b =>
            b.Navigation("WatchHistories"));

        modelBuilder.Entity("MovieRecommender.Core.Entities.User", b =>
            b.Navigation("WatchHistories"));
#pragma warning restore 612, 618
    }
}
