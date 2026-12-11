using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;

namespace MenuPlanner
{
    //настройка базы данных
    public class AppDbContext : DbContext
    {
        public DbSet<Ingredient> Ingredients { get; set; }
        public DbSet<Dish> Dishes { get; set; }
        public DbSet<HotDish> HotDishes { get; set; }
        public DbSet<ColdSalad> ColdSalads { get; set; }
        public DbSet<Beverage> Beverages { get; set; }
        public DbSet<DishIngredient> DishIngredients { get; set; }
        public DbSet<DailyMenu> DailyMenus { get; set; }

        public AppDbContext()
        {
        }

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        //Настройка подключения к PostgreSQL
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseNpgsql(
                    "Host=localhost;" +
                    "Port=5433;" +
                    "Database=MenuPlanner;" +
                    "Username=postgres;" +
                    "Password=MenuPlanner;");
            }
        }

        //связи и наследования в базе данных
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Dish>()
                .HasDiscriminator<string>("dish_type")
                .HasValue<HotDish>("Hot")
                .HasValue<ColdSalad>("Salad")
                .HasValue<Beverage>("Beverage");

            modelBuilder.Entity<DishIngredient>()
                .HasOne(di => di.Dish)
                .WithMany(d => d.Ingredients)
                .HasForeignKey(di => di.DishId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Dish>()
                .Navigation(d => d.Ingredients)
                .UsePropertyAccessMode(PropertyAccessMode.Field);

            modelBuilder.Entity<DishIngredient>()
                .HasOne(di => di.Ingredient)
                .WithMany()
                .HasForeignKey(di => di.IngredientId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<DailyMenu>()
                .HasMany(m => m.Dishes)
                .WithMany();

            modelBuilder.Entity<DailyMenu>()
                .Navigation(m => m.Dishes)
                .UsePropertyAccessMode(PropertyAccessMode.Field);
        }
    }

    public class EfDishRepository : IDishRepository
    {
        private readonly AppDbContext _context;

        public EfDishRepository(AppDbContext context)
        {
            _context = context;
        }

        public Dish? GetById(int id)
        {
            return _context.Dishes
                .Include(d => d.Ingredients)
                .ThenInclude(di => di.Ingredient)
                .FirstOrDefault(d => d.Id == id);
        }

        public List<Dish> GetAll()
        {
            return _context.Dishes
                .Include(d => d.Ingredients)
                .ThenInclude(di => di.Ingredient)
                .ToList();
        }

        public void Add(Dish dish)
        {
            _context.Dishes.Add(dish);
            _context.SaveChanges();
        }

        public void Update(Dish dish)
        {
            _context.Dishes.Update(dish);
            _context.SaveChanges();
        }

        public void Delete(int id)
        {
            var dish = _context.Dishes.FirstOrDefault(d => d.Id == id);
            if (dish != null)
            {
                _context.Dishes.Remove(dish);
                _context.SaveChanges();
            }
        }
    }

    public class EfMenuRepository : IMenuRepository
    {
        private readonly AppDbContext _context;

        public EfMenuRepository(AppDbContext context)
        {
            _context = context;
        }

        public DailyMenu? GetByDate(DateTime date)
        {
            return _context.DailyMenus
                .Include(m => m.Dishes)
                .ThenInclude(d => d.Ingredients)
                .ThenInclude(di => di.Ingredient)
                .FirstOrDefault(m => m.Date.Date == date.Date);
        }

        public List<DailyMenu> GetAll()
        {
            return _context.DailyMenus
                .Include(m => m.Dishes)
                .ThenInclude(d => d.Ingredients)
                .ThenInclude(di => di.Ingredient)
                .OrderByDescending(m => m.Id)
                .ToList();
        }

        public void Save(DailyMenu menu)
        {
            var attachedDishes = new List<Dish>();
            foreach (var dish in menu.Dishes)
            {
                var existing = _context.Dishes.FirstOrDefault(d => d.Id == dish.Id);
                attachedDishes.Add(existing ?? dish);
            }
            menu.SetDishes(attachedDishes);
            menu.Date = DateTime.SpecifyKind(menu.Date, DateTimeKind.Utc);

            _context.DailyMenus.Add(menu);
            _context.SaveChanges();
        }
    }
}
