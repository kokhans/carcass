// MIT License
//
// Copyright (c) 2022-2026 Serhii Kokhan
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using Carcass.Data.EntityFrameworkCore.Entities.Abstracts;
using Carcass.Data.EntityFrameworkCore.Extensions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shouldly;
using Xunit;

namespace Carcass.Data.EntityFrameworkCore.UnitTests;

public sealed class ModelBuilderExtensionsTests
{
    [Fact]
    public void GivenEntity_WhenApplySnakeCaseNamingConvention_ThenShouldConvertNames()
    {
        // Arrange
        ModelBuilder modelBuilder = new();
        modelBuilder.Entity<SnakeEntity>(builder =>
        {
            builder.ToTable("TestEntities");
            builder.HasKey(entity => entity.Id);
            builder.Property(entity => entity.FirstName).HasColumnName("FirstName");
            builder.HasIndex(entity => entity.FirstName).HasDatabaseName("IX_TestEntities_FirstName");
        });

        // Act
        modelBuilder.ApplySnakeCaseNamingConvention();

        // Assert
        IMutableEntityType entityType = modelBuilder.Model.FindEntityType(typeof(SnakeEntity))!;
        entityType.GetTableName().ShouldBe("test_entities");
        entityType.FindProperty(nameof(SnakeEntity.FirstName))!.GetColumnName().ShouldBe("first_name");
        entityType.GetIndexes().Single().GetDatabaseName().ShouldBe("ix_test_entities_first_name");
    }

    [Fact]
    public void GivenAspNetPrefixedTables_WhenDeleteAspNetPrefix_ThenShouldRemovePrefixOrdinally()
    {
        // Arrange
        ModelBuilder modelBuilder = new();
        modelBuilder.Entity<UpperPrefixEntity>().ToTable("AspNetUsers");
        modelBuilder.Entity<MixedCaseEntity>().ToTable("aspNetUsers");

        // Act
        modelBuilder.DeleteAspNetPrefix();

        // Assert
        modelBuilder.Model.FindEntityType(typeof(UpperPrefixEntity))!.GetTableName().ShouldBe("Users");
        modelBuilder.Model.FindEntityType(typeof(MixedCaseEntity))!.GetTableName().ShouldBe("aspNetUsers");
    }

    [Fact]
    public void GivenSoftDeletableEntity_WhenApplyIsDeletedQueryFilter_ThenShouldExcludeDeletedRows()
    {
        // Arrange
        using SqliteConnection connection = new("DataSource=:memory:");
        connection.Open();
        DbContextOptions<FilterDbContext> options = new DbContextOptionsBuilder<FilterDbContext>()
            .UseSqlite(connection)
            .Options;
        using FilterDbContext context = new(options);
        context.Database.EnsureCreated();
        context.SoftEntities.Add(new SoftEntity { Id = Guid.NewGuid(), IsDeleted = true });
        context.SaveChanges();

        // Act
        List<SoftEntity> visibleEntities = context.SoftEntities.AsNoTracking().ToList();

        // Assert
        visibleEntities.ShouldBeEmpty();
    }

    [Fact]
    public void GivenAssemblyWithConfiguration_WhenApplyEntityConfigurations_ThenShouldApplyConfiguration()
    {
        // Arrange
        ModelBuilder modelBuilder = new();

        // Act
        modelBuilder.ApplyEntityConfigurations(typeof(ModelBuilderExtensionsTests).Assembly);

        // Assert
        modelBuilder.Model.FindEntityType(typeof(ConfiguredEntity))!.GetTableName().ShouldBe("configured_entities");
    }

    private sealed class FilterDbContext(DbContextOptions<FilterDbContext> options) : DbContext(options)
    {
        public DbSet<SoftEntity> SoftEntities => Set<SoftEntity>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyIsDeletedQueryFilter();
        }
    }

    private sealed class SnakeEntity
    {
        public Guid Id { get; set; }
        public string? FirstName { get; set; }
    }

    private sealed class UpperPrefixEntity
    {
        public Guid Id { get; set; }
    }

    private sealed class MixedCaseEntity
    {
        public Guid Id { get; set; }
    }

    private sealed class SoftEntity : ISoftDeletableEntity
    {
        public Guid Id { get; set; }
        public bool IsDeleted { get; set; }
    }

    public sealed class ConfiguredEntity
    {
        public Guid Id { get; set; }
    }

    public sealed class ConfiguredEntityConfiguration : IEntityTypeConfiguration<ConfiguredEntity>
    {
        public void Configure(EntityTypeBuilder<ConfiguredEntity> builder) =>
            builder.ToTable("configured_entities");
    }
}