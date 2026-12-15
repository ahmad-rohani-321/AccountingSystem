using AccountingSystem.Data;
using AccountingSystem.Models.Inventory;
using AccountingSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;
using System.Xml;

namespace AccountingSystem.Controllers.ApiControllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class InventoryController(ApplicationDbContext context, IHttpContextAccessor accessor, IWebHostEnvironment environment) : ControllerBase
    {
        private readonly ApplicationDbContext _context = context;
        private readonly IHttpContextAccessor _accessor = accessor;
        private readonly IWebHostEnvironment _environemnt = environment;
        #region stock related

        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Stock)]

        [HttpPost("CreateStock")]
        public async Task<ActionResult> CreateStock(StockViewModel model)
        {
            string user = _accessor.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier).Value;
            if (model.Name == null || model.Name.Equals(string.Empty))
            {
                return BadRequest("نوم حتمی لیکل حتمي دي.");
            }
            else if (await _context.WareHouses.AnyAsync(m => m.Name == model.Name))
            {
                return BadRequest("لیکل سوی نوم تکراري دی.");
            }
            else
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    await _context.WareHouses.AddAsync(
                        new Models.Inventory.WareHouse()
                        {
                            Name = model.Name,
                            CreationDate = DateTime.Now,
                            CreatedByUserId = user,
                            Description = model.Description,
                            IsActive = true
                        }
                        );
                    await _context.UserHistories.AddAsync(
                        new Models.Identity.UserHistory()
                        {
                            CreatedByUserId = user,
                            CreationDate = DateTime.Now,
                            Details = $"د {model.Name} په نوم ګدام جوړ سو.",
                            ModelName = "ګدامونه"
                        }
                        );
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                    return Ok();
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(ex.Message);
                }
            }
        }

        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Stock)]

        [HttpPut("UpdateStock")]
        public async Task<ActionResult> UpdateStock(StockViewModel model)
        {
            string user = _accessor.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier).Value;
            if (model.Id == 0)
            {
                return BadRequest("شخص نه دی انتخاب سوی");
            }
            else if (model.Name == null || model.Name.Equals(string.Empty))
            {
                return BadRequest("نوم حتمی لیکل حتمي دي.");
            }
            else if (await _context.WareHouses.Where(x => x.ID != model.Id).AnyAsync(m => m.Name == model.Name))
            {
                return BadRequest("لیکل سوی نوم تکراري دی.");
            }
            else
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    var getStock = await _context.WareHouses.FindAsync(model.Id);
                    getStock.Name = model.Name;
                    getStock.Description = model.Description;

                    await _context.UserHistories.AddAsync(
                        new Models.Identity.UserHistory()
                        {
                            CreatedByUserId = user,
                            CreationDate = DateTime.Now,
                            Details = $"د {model.Name} په نوم ګدام تغیر سو.",
                            ModelName = "ګدامونه"
                        }
                        );

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                    return Ok();
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(ex.Message);
                }
            }
        }

        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Stock)]

        [HttpPut("ChangeStockActivation/{id}")]
        public async Task<ActionResult> ChangeStockActivation(int id)
        {
            string user = _accessor.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier).Value;
            if (id == 0)
            {
                return BadRequest("ګدام نه دی انتخاب سوی.");
            }
            else
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    var getStock = await _context.WareHouses.FindAsync(id);
                    getStock.IsActive = !getStock.IsActive;

                    string activeStatus = getStock.IsActive ? "فعال" : "غیر فعال";
                    await _context.UserHistories.AddAsync(
                        new Models.Identity.UserHistory()
                        {
                            CreatedByUserId = user,
                            CreationDate = DateTime.Now,
                            Details = $"د {getStock.Name} به نوم ګدام {activeStatus} سو.",
                            ModelName = "ګدامونه"
                        }
                        );
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                    return Ok();
                }
                catch (Exception ex)
                {
                    return BadRequest(ex.Message);
                }
            }
        }

        [HttpGet("GetStockList")]
        public async Task<ActionResult> GetStockList()
        {
            var list = (await _context.WareHouses.ToArrayAsync())
                        .Select(s => new StockViewModel()
                        {
                            Id = s.ID,
                            Name = s.Name,
                            Description = s.Description,
                            IsActive = s.IsActive
                        }).ToList();
            return Ok(list);
        }

        [HttpGet("GetActiveStockList")]
        public async Task<ActionResult> GetActiveStockList()
        {
            var list = (await _context.WareHouses.Where(x => x.IsActive).ToArrayAsync())
                        .Select(s => new StockViewModel()
                        {
                            Id = s.ID,
                            Name = s.Name
                        }).ToList();
            return Ok(list);
        }
        #endregion

        #region categories
        [HttpGet("GetActiveCatsList")]
        public async Task<ActionResult> GetActiveCatsList()
        {
            var data = (await _context.Categories.Where(x => x.IsActive).ToArrayAsync())
                .Select(c => new CategoryViewModel()
                {
                    Id = c.ID,
                    Description = c.Description,
                    IsActive = c.IsActive,
                    Name = c.Name,
                }).ToList();
            return Ok(data);
        }

        [HttpGet("GetCatsList")]
        public async Task<ActionResult> GetCatsList()
        {
            var data = (await _context.Categories.ToArrayAsync())
                .Select(c => new CategoryViewModel()
                {
                    Id = c.ID,
                    Description = c.Description,
                    IsActive = c.IsActive,
                    Name = c.Name,
                }).ToList();
            return Ok(data);
        }
        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Stock)]
        [HttpPost("CreateCategory")]
        public async Task<ActionResult> CreateCategory(CategoryViewModel model)
        {
            string user = _accessor.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier).Value;
            if (model.Name == null || model.Name.Equals(string.Empty))
            {
                return BadRequest("د کټګوري نوم حتمي دی.");
            }
            else if (await _context.Categories.AnyAsync(x => x.Name == model.Name))
            {
                return BadRequest("د کټګوری نوم تکراري دی.");
            }
            else
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    await _context.Categories.AddAsync(new Models.Inventory.Category()
                    {
                        CreatedByUserId = user,
                        CreationDate = DateTime.Now,
                        IsActive = true,
                        Description = model.Description,
                        Name = model.Name
                    });
                    await _context.UserHistories.AddAsync(new Models.Identity.UserHistory()
                    {
                        CreatedByUserId = user,
                        CreationDate = DateTime.Now,
                        Details = $"د {model.Name} په نوم کټیګوري جوړه سوه.",
                        ModelName = "کټیګوري"
                    });
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                    return Ok();
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(ex.Message);
                }
            }
        }
        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Stock)]
        [HttpPut("UpdateCategory")]
        public async Task<ActionResult> UpdateCategory(CategoryViewModel model)
        {
            string user = _accessor.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier).Value;
            if(model == null || model.Id == 0)
            {
                return BadRequest("کټیګوري نه ده انتخاب سوې.");
            }
            else if (model.Name == null || model.Name.Equals(string.Empty))
            {
                return BadRequest("د کټګوري نوم حتمي دی.");
            }
            else if (await _context.Categories.Where(x => x.ID != model.Id).AnyAsync(x => x.Name == model.Name))
            {
                return BadRequest("د کټګوری نوم تکراري دی.");
            }
            else
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    var category = await _context.Categories.FindAsync(model.Id);
                    category.Name = model.Name;
                    category.Description = model.Description;

                    await _context.UserHistories.AddAsync(new Models.Identity.UserHistory()
                    {
                        CreatedByUserId = user,
                        CreationDate = DateTime.Now,
                        Details = $"د {model.Name} په نوم کټیګوري تغیر سوه.",
                        ModelName = "کټیګوري"
                    });
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                    return Ok();
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(ex.Message);
                }
            }
        }
        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Stock)]
        [HttpPut("ChangeCategoryActivation/{id}")]
        public async Task<ActionResult> UpdateCategory(int id)
        {
            string user = _accessor.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier).Value;
            var cat = await _context.Categories.FindAsync(id);
            if(id == 0)
            {
                return BadRequest("کټیګوري نه ده انتخاب سوې.");
            }
            else if (cat == null)
            {
                return BadRequest("کټیګوري نه ده انتخاب سوې.");
            }
            else
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    cat.IsActive = !cat.IsActive;

                    await _context.UserHistories.AddAsync(new Models.Identity.UserHistory()
                    {
                        CreatedByUserId = user,
                        CreationDate = DateTime.Now,
                        Details = $"د {cat.Name} په نوم کټیګوري فعالیت تغیر سو.",
                        ModelName = "کټیګوري"
                    });
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                    return Ok();
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(ex.Message);
                }
            }
        }
        #endregion

        #region units
        [HttpGet("GetActiveUnitsList")]
        public async Task<ActionResult> GetActiveUnistList()
        {
            var list = (await _context.Units.Where(x => x.IsActive).ToArrayAsync())
                .Select(c => new UnitsViewModel()
                {
                    Id = c.ID,
                    Description = c.Description,
                    IsActive = c.IsActive,
                    Name = c.Name
                }).ToList();
                return Ok(list);
        }
        [HttpGet("GetUnitsList")]
        public async Task<ActionResult> GetUnitsList()
        {
            var data = (await _context.Units.ToArrayAsync())
                .Select(c => new UnitsViewModel()
                {
                    Id = c.ID,
                    Description = c.Description,
                    IsActive = c.IsActive,
                    Name = c.Name
                }).ToList();
            return Ok(data);
        }
        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Stock)]
        [HttpPost("CreateUnit")]
        public async Task<ActionResult> CreateUnit(UnitsViewModel model)
        {
            string user = _accessor.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier).Value;
            if (model.Name == null || model.Name.Equals(string.Empty))
            {
                return BadRequest("د واحد نوم حتمي دی.");
            }
            else if (await _context.Categories.AnyAsync(x => x.Name == model.Name))
            {
                return BadRequest("د واحد نوم تکراري دی.");
            }
            else
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    await _context.Units.AddAsync(new Models.Inventory.Unit()
                    {
                        CreatedByUserId = user,
                        CreationDate = DateTime.Now,
                        IsActive = true,
                        Description = model.Description,
                        Name = model.Name
                    });
                    await _context.UserHistories.AddAsync(new Models.Identity.UserHistory()
                    {
                        CreatedByUserId = user,
                        CreationDate = DateTime.Now,
                        Details = $"د {model.Name} په نوم واحد جوړ سو.",
                        ModelName = "واحد"
                    });
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                    return Ok();
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(ex.Message);
                }
            }
        }
        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Stock)]
        [HttpPut("UpdateUnit")]
        public async Task<ActionResult> UpdateUnit(UnitsViewModel model)
        {
            string user = _accessor.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier).Value;
            if(model == null || model.Id == 0)
            {
                return BadRequest("واحد نه دی انتخاب سوې.");
            }
            else if (model.Name == null || model.Name.Equals(string.Empty))
            {
                return BadRequest("د واحد نوم حتمي دی.");
            }
            else if (await _context.Units.Where(x => x.ID != model.Id).AnyAsync(x => x.Name == model.Name))
            {
                return BadRequest("د واحد نوم تکراري دی.");
            }
            else
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    var unit = await _context.Units.FindAsync(model.Id);
                    unit.Name = model.Name;
                    unit.Description = model.Description;

                    await _context.UserHistories.AddAsync(new Models.Identity.UserHistory()
                    {
                        CreatedByUserId = user,
                        CreationDate = DateTime.Now,
                        Details = $"د {model.Name} په نوم واحد تغیر سو.",
                        ModelName = "واحد"
                    });
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                    return Ok();
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(ex.Message);
                }
            }
        }
        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Stock)]
        [HttpPut("ChangeUnitActivation/{id}")]
        public async Task<ActionResult> UpdateUnit(int id)
        {
            string user = _accessor.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier).Value;
            var unit = await _context.Units.FindAsync(id);
            if(id == 0)
            {
                return BadRequest("واحد نه دی انتخاب سوی.");
            }
            else if (unit == null)
            {
                return BadRequest("واحد نه دی انتخاب سوی.");
            }
            else
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    unit.IsActive = !unit.IsActive;

                    await _context.UserHistories.AddAsync(new Models.Identity.UserHistory()
                    {
                        CreatedByUserId = user,
                        CreationDate = DateTime.Now,
                        Details = $"د {unit.Name} په نوم واحد فعالیت تغیر سو.",
                        ModelName = "واحد"
                    });
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                    return Ok();
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(ex.Message);
                }
            }
        } 

        [HttpGet("GetUnitConversions/{id}")]
        public async Task<ActionResult> GetUnitConversions(int id)
        {
            var allUnits = await _context.Units.Where(x => x.IsActive).ToListAsync();
            var itemUnits = await _context.UnitConversion.Where(x => x.ItemID == id).ToListAsync();

            var data = allUnits.Select(unit =>
                {
                    var conversion = itemUnits.FirstOrDefault(x =>
                        x.SubUnitID == unit.ID);

                    var mainUnit = allUnits.FirstOrDefault(x =>
                        x.ID == conversion?.MainUnitId);

                    return new UnitConversionViewModel
                    {
                        Id = conversion?.ID ?? 0,

                        SubUnitId = unit.ID,
                        SubUnitName = unit.Name,

                        MainUnitQuantity = conversion?.MainAmount ?? 0,
                        SubUnitQuantity = conversion?.SubAmount ?? 0,

                        Remarks = conversion?.Remarks
                    };
                }).ToList();
            return Ok(data);
        }

        [HttpGet("GetUnitConversionsOnly/{id}")]
        public async Task<ActionResult> GetUnitConversionsOnly(int id)
        {
            if (!await _context.Items.AnyAsync(x => x.ID == id))
            {
                return BadRequest("جنس نه دی موجود!");
            }
            else
            {
                var units = (await _context.UnitConversion
                        .Include(x => x.SubUnit)
                        .Where(x => x.ItemID == id && x.MainAmount > 0)
                        .ToArrayAsync())
                        .Select(x => new UnitConversionViewModel()
                        {
                            Id = x.ID,
                            SubUnitName = x.SubUnit.Name,
                            MainUnitQuantity = x.MainAmount
                        }).ToList();
                return Ok(units);
            }
        }
        #endregion

        #region items
        [HttpGet("Next-Code")]
        public async Task<ActionResult> NextCode()
        {
            const string prefix = "ITM";
            const int pad = 3;

            var existing = await _context.Items
                .AsNoTracking()
                .Where(i => i.SKU != null && i.SKU.StartsWith(prefix))
                .Select(i => i.SKU)
                .ToListAsync();

            var max = 0;
            foreach (var sku in existing)
            {
                if (string.IsNullOrWhiteSpace(sku))
                    continue;

                var trimmed = sku.Trim();
                if (!trimmed.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    continue;

                var numberPart = trimmed[prefix.Length..];
                if (numberPart.Length == 0)
                    continue;

                if (int.TryParse(numberPart, out var n) && n > max)
                    max = n;
            }

            // Find the first unused candidate to be safe under concurrent inserts.
            for (var n = max + 1; n < max + 10000; n++)
            {
                var candidate = prefix + n.ToString().PadLeft(pad, '0');
                var exists = await _context.Items.AsNoTracking().AnyAsync(i => i.SKU.ToLower() == candidate.ToLower());
                if (!exists)
                    return Ok(candidate);
            }

            // Fallback (should be unreachable).
            return Ok(prefix + (max + 1).ToString().PadLeft(pad, '0'));
        }

        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Stock)]

        [HttpPost("CreateItem")]
        public async Task<ActionResult> CreateItem(ItemsViewModel request)
        {
            string user = _accessor.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier).Value;
            string extension = request.ImageFile != null ? Path.GetExtension(request.ImageFile.FileName).ToLowerInvariant() : "";
            

            string[] allowedExtensions = { ".jpg", ".jpeg", ".png" };
            if (request.Name == null || request.Name.Equals(string.Empty))
            {
                return BadRequest("د جنس نوم حتمي دی");
            }
            else if (request.Code == null || request.Code.Equals(string.Empty))
            {
                return BadRequest("جنس کوډ حتمي دی.");
            }
            else if (request.CategoryId == 0)
            {
                return BadRequest("کټیګوري حتمي ده.");
            }
            else if (request.MainUnitId == 0)
            {
                return BadRequest("عمومي واحد حتمی دی.");
            }
            else if (request.ImageFile != null && !allowedExtensions.Contains(extension))
            {
                return BadRequest("یوازي عکس قبول کیږي!");
            }
            else if (await _context.Items.AnyAsync(x => x.NativeName == request.Name))
            {
                return BadRequest($"جنس نوم تکراري دی.");
            }
            else if (await _context.Items.AnyAsync(x => x.ID != request.Id && x.SKU == request.Name))
            {
                return BadRequest("جنس کوډ تکراري دی.");
            }
            else if (await _context.Items.AnyAsync(x => x.ID != request.Id && x.SerialNumber != null && x.SerialNumber == request.SerialNo))
            {
                return BadRequest("جنس سیریل نمبر حتمي دی.");
            }
            else if (request.UnitConversions.Count(u => 
                u.MainUnitQuantity != 0 && u.SubUnitQuantity != 0) > 0 && 
                !request.UnitConversions.Any(
                u => u.MainUnitQuantity < 0 || u.SubUnitQuantity < 0 ||
                (u.MainUnitQuantity >= 0 && u.SubUnitQuantity > 0) || 
                (u.MainUnitQuantity > 0 && u.SubUnitQuantity >= 0)
            ))
            {
                return BadRequest("واحدونه اصلاح کړئ");
            }
            else
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    string fileName = "default.png";
                    if (request.ImageFile != null)
                    {
                        fileName = $"{Guid.NewGuid()}{Path.GetExtension(request.ImageFile.FileName)}";
                        var path = Path.Combine(_environemnt.WebRootPath, "Items", fileName);

                        await using var stream = new FileStream(path, FileMode.Create);
                        await request.ImageFile.CopyToAsync(stream);
                    }

                    var newItem = await _context.Items.AddAsync(new Item()
                    {
                        NativeName = request.Name,
                        AliasName = request.SecondName,
                        CategoryId = request.CategoryId,
                        CreatedByUserId = user,
                        CreationDate = DateTime.Now,
                        Description = request.Description,
                        ImageName = fileName,
                        IsActive = true,
                        MinimumQuantity = request.MinQuantity,
                        SerialNumber = request.SerialNo,
                        SKU = request.Code,
                        UnitId = request.MainUnitId
                    });
                    await _context.SaveChangesAsync();

                    foreach (var unit in request.UnitConversions)
                    {
                        if (unit.SubUnitId == newItem.Entity.UnitId)
                        {
                            await _context.UnitConversion.AddAsync(new UnitConversion()
                            {
                                CreatedByUserId = user,
                                CreationDate = DateTime.Now,
                                ItemID = newItem.Entity.ID,
                                MainUnitId = newItem.Entity.UnitId,
                                SubUnitID = newItem.Entity.UnitId,
                                MainAmount = 1,
                                SubAmount = 1,
                                ExchangedAmount = 1,
                                Remarks = string.Empty
                            });
                        }
                        else
                        {
                            if (unit.MainUnitQuantity > 0 && unit.SubUnitQuantity > 0)
                            {
                                await _context.UnitConversion.AddAsync(new UnitConversion()
                                {
                                    CreatedByUserId = user,
                                    CreationDate = DateTime.Now,
                                    ItemID = newItem.Entity.ID,
                                    MainAmount = unit.MainUnitQuantity,
                                    SubAmount = unit.SubUnitQuantity,
                                    SubUnitID = unit.SubUnitId,
                                    MainUnitId = newItem.Entity.UnitId,
                                    Remarks = unit.Remarks,
                                    ExchangedAmount = unit.SubUnitQuantity / unit.MainUnitQuantity
                                });
                            }
                        }
                    }
                    await _context.UserHistories.AddAsync(new Models.Identity.UserHistory()
                    {
                        CreatedByUserId = user,
                        CreationDate = DateTime.Now,
                        Details = $"د {newItem.Entity.NativeName} په نوم جنس اضافه سو.",
                        ModelName = "اجناس"
                    });
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                    return Ok();
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(ex.Message);
                }
            }

        }

        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Stock)]
        [HttpGet("DownloadItemTemplate")]
        public async Task<IActionResult> DownloadItemTemplate(CancellationToken cancellationToken)
        {
            var categories = await _context.Categories.Where(x => x.IsActive).OrderBy(x => x.Name)
                .Select(x => new { x.ID, x.Name }).ToListAsync(cancellationToken);
            var units = await _context.Units.Where(x => x.IsActive).OrderBy(x => x.Name)
                .Select(x => new { x.ID, x.Name }).ToListAsync(cancellationToken);
            return File(ItemImportWorkbook.Create(categories.Select(x => (x.ID, x.Name)), units.Select(x => (x.ID, x.Name))),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "items-template.xlsx");
        }

        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Stock)]
        [HttpPost("ReadItemWorkbook")]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(ItemImportWorkbook.MaxFileSize + 65536)]
        public IActionResult ReadItemWorkbook(IFormFile file)
        {
            if (file == null || file.Length == 0 || file.Length > ItemImportWorkbook.MaxFileSize ||
                !string.Equals(Path.GetExtension(file.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest("تر ۵ مېګابایټ پورې د اېکسل (XLSX) فایل انتخاب کړئ.");
            }

            try
            {
                using var stream = file.OpenReadStream();
                var rows = ItemImportWorkbook.Read(stream);
                return rows.Count == 0 ? BadRequest("په اېکسل فایل کې جنس نه دی لیکل شوی.") : Ok(rows);
            }
            catch (Exception ex) when (ex is InvalidDataException or XmlException or IOException)
            {
                return BadRequest("د اېکسل فایل لوستل نه شو. همدا نمونه وکاروئ او تر ۵۰۰ پورې اجناس پکې ولیکئ.");
            }
        }

        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Stock)]
        [HttpGet("GetBulkItemOptions")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> GetBulkItemOptions(CancellationToken cancellationToken)
        {
            var categories = await _context.Categories.Where(x => x.IsActive).OrderBy(x => x.Name)
                .Select(x => new { Id = x.ID, x.Name }).ToListAsync(cancellationToken);
            var units = await _context.Units.Where(x => x.IsActive).OrderBy(x => x.Name)
                .Select(x => new { Id = x.ID, x.Name }).ToListAsync(cancellationToken);
            var existingItems = await _context.Items.Select(x => new { Name = x.NativeName, Code = x.SKU, SerialNo = x.SerialNumber })
                .ToListAsync(cancellationToken);

            return Ok(new { Categories = categories, Units = units, ExistingItems = existingItems });
        }

        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Stock)]
        [HttpPost("CreateItems")]
        [Consumes("application/json")]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> CreateItems(List<ItemsViewModel> request, CancellationToken cancellationToken)
        {
            return SaveBulkItems(request, new Dictionary<int, IFormFile>(), cancellationToken);
        }

        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Stock)]
        [HttpPost("CreateItems")]
        [Consumes("multipart/form-data")]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(30 * 1024 * 1024)]
        public async Task<IActionResult> CreateItemsWithImages([FromForm] string items, CancellationToken cancellationToken)
        {
            List<ItemsViewModel> request;
            try
            {
                request = JsonSerializer.Deserialize<List<ItemsViewModel>>(items ?? "", new JsonSerializerOptions(JsonSerializerDefaults.Web));
            }
            catch (JsonException)
            {
                return BadRequest("د اجناسو معلومات سم نه دي.");
            }

            var images = new Dictionary<int, IFormFile>();
            var files = (await Request.ReadFormAsync(cancellationToken)).Files;
            if (files.Sum(file => file.Length) > 25 * 1024 * 1024)
            {
                return BadRequest("د ټولو عکسونو اندازه باید تر ۲۵ مېګابایټ پورې وي.");
            }

            foreach (var file in files)
            {
                if (!int.TryParse(file.Name, out var index) || index < 0 || index >= (request?.Count ?? 0) ||
                    !images.TryAdd(index, file))
                {
                    return BadRequest("عکس له سم قطار سره وتړئ.");
                }

                if (!await IsValidBulkItemImage(file, cancellationToken))
                {
                    return BadRequest($"{index + 1} قطار: تر ۵ مېګابایټ پورې PNG، JPG یا JPEG عکس انتخاب کړئ.");
                }
            }

            return await SaveBulkItems(request, images, cancellationToken);
        }

        private async Task<IActionResult> SaveBulkItems(List<ItemsViewModel> request, Dictionary<int, IFormFile> images, CancellationToken cancellationToken)
        {
            if (request == null || request.Count == 0 || request.Count > ItemImportWorkbook.MaxRows)
            {
                return BadRequest("له ۱ څخه تر ۵۰۰ پورې اجناس ثبت کړئ.");
            }

            string user = _accessor.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier).Value;
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            var existing = await _context.Items.Select(x => new { x.NativeName, x.SKU, x.SerialNumber }).ToListAsync(cancellationToken);
            var names = existing.Select(x => x.NativeName?.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var codes = existing.Select(x => x.SKU?.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var serialNumbers = existing.Select(x => x.SerialNumber?.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var categories = (await _context.Categories.Where(x => x.IsActive).Select(x => x.ID).ToListAsync(cancellationToken)).ToHashSet();
            var units = (await _context.Units.Where(x => x.IsActive).Select(x => x.ID).ToListAsync(cancellationToken)).ToHashSet();
            var date = DateTime.Now;
            var uploads = new List<(IFormFile File, string Name)>();

            for (var index = 0; index < request.Count; index++)
            {
                var item = request[index];
                var row = index + 1;
                if (item == null || string.IsNullOrWhiteSpace(item.Name) || string.IsNullOrWhiteSpace(item.Code))
                {
                    return BadRequest($"{row} قطار: د جنس نوم او کوډ اړین دي.");
                }

                var name = item.Name.Trim();
                var code = item.Code.Trim();
                var serialNo = string.IsNullOrWhiteSpace(item.SerialNo) ? null : item.SerialNo.Trim();
                if (!names.Add(name))
                {
                    return BadRequest($"{row} قطار: د جنس نوم تکراري دی.");
                }
                if (!codes.Add(code))
                {
                    return BadRequest($"{row} قطار: د جنس کوډ تکراري دی.");
                }
                if (serialNo != null && !serialNumbers.Add(serialNo))
                {
                    return BadRequest($"{row} قطار: سیریل نمبر تکراري دی.");
                }
                if (item.MinQuantity < 0 || !categories.Contains(item.CategoryId) || !units.Contains(item.MainUnitId))
                {
                    return BadRequest($"{row} قطار: کټیګوري، عمومي واحد او د کمښت اندازه اصلاح کړئ.");
                }

                var conversions = item.UnitConversions ?? [];
                var usedUnits = new HashSet<int>() { item.MainUnitId };
                if (conversions.Count > ItemImportWorkbook.MaxConversions || conversions.Any(x => x == null ||
                    !units.Contains(x.SubUnitId) || !usedUnits.Add(x.SubUnitId) || x.MainUnitQuantity <= 0 || x.SubUnitQuantity <= 0))
                {
                    return BadRequest($"{row} قطار: فرعي واحدونه او د هغوی اندازې اصلاح کړئ.");
                }

                var newItem = new Item()
                {
                    NativeName = name,
                    AliasName = item.SecondName?.Trim(),
                    CategoryId = item.CategoryId,
                    CreatedByUserId = user,
                    CreationDate = date,
                    Description = item.Description?.Trim(),
                    ImageName = "default.png",
                    IsActive = true,
                    MinimumQuantity = item.MinQuantity,
                    SerialNumber = serialNo,
                    SKU = code,
                    UnitId = item.MainUnitId
                };
                if (images.TryGetValue(index, out var image))
                {
                    newItem.ImageName = $"{Guid.NewGuid()}{Path.GetExtension(image.FileName).ToLowerInvariant()}";
                    uploads.Add((image, newItem.ImageName));
                }
                _context.Items.Add(newItem);
                _context.UnitConversion.Add(new UnitConversion()
                {
                    Item = newItem,
                    CreatedByUserId = user,
                    CreationDate = date,
                    MainUnitId = newItem.UnitId,
                    SubUnitID = newItem.UnitId,
                    MainAmount = 1,
                    SubAmount = 1,
                    ExchangedAmount = 1,
                    Remarks = string.Empty
                });
                foreach (var unit in conversions)
                {
                    decimal exchangedAmount;
                    try
                    {
                        exchangedAmount = unit.SubUnitQuantity / unit.MainUnitQuantity;
                    }
                    catch (OverflowException)
                    {
                        return BadRequest($"{row} قطار: د فرعي واحد د بدلون اندازه سمه نه ده.");
                    }
                    if (exchangedAmount <= 0)
                    {
                        return BadRequest($"{row} قطار: د فرعي واحد د بدلون اندازه سمه نه ده.");
                    }

                    _context.UnitConversion.Add(new UnitConversion()
                    {
                        Item = newItem,
                        CreatedByUserId = user,
                        CreationDate = date,
                        MainUnitId = newItem.UnitId,
                        SubUnitID = unit.SubUnitId,
                        MainAmount = unit.MainUnitQuantity,
                        SubAmount = unit.SubUnitQuantity,
                        ExchangedAmount = exchangedAmount,
                        Remarks = unit.Remarks?.Trim() ?? string.Empty
                    });
                }
                _context.UserHistories.Add(new Models.Identity.UserHistory()
                {
                    CreatedByUserId = user,
                    CreationDate = date,
                    Details = $"د {name} په نوم جنس اضافه سو.",
                    ModelName = "اجناس"
                });
            }

            var writtenFiles = new List<string>();
            var committed = false;
            try
            {
                if (uploads.Count > 0)
                {
                    var folder = Path.Combine(_environemnt.WebRootPath, "Items");
                    Directory.CreateDirectory(folder);
                    foreach (var upload in uploads)
                    {
                        var path = Path.Combine(folder, upload.Name);
                        await using var stream = new FileStream(path, FileMode.CreateNew);
                        writtenFiles.Add(path);
                        await upload.File.CopyToAsync(stream, cancellationToken);
                    }
                }
                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                committed = true;
                return Ok();
            }
            catch (Exception ex) when (ex is DbUpdateException or IOException or UnauthorizedAccessException)
            {
                return BadRequest("اجناس ثبت نه شول. معلومات وګورئ او بیا هڅه وکړئ.");
            }
            finally
            {
                if (!committed)
                {
                    foreach (var path in writtenFiles)
                    {
                        System.IO.File.Delete(path);
                    }
                }
            }
        }

        private static async Task<bool> IsValidBulkItemImage(IFormFile file, CancellationToken cancellationToken)
        {
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (extension is not (".png" or ".jpg" or ".jpeg") || file.Length < 8 || file.Length > 5 * 1024 * 1024)
            {
                return false;
            }

            using var stream = file.OpenReadStream();
            var header = new byte[8];
            await stream.ReadExactlyAsync(header, cancellationToken);
            return extension == ".png"
                ? header.AsSpan().SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })
                : header.AsSpan().StartsWith(new byte[] { 255, 216, 255 });
        }

        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Stock)]

        [HttpPut("UpdateItem")]
        public async Task<ActionResult> UpdateItem(ItemsViewModel request)
        {
            string user = _accessor.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier).Value;
            string extension = request.ImageFile != null ? Path.GetExtension(request.ImageFile.FileName).ToLowerInvariant() : "";
            

            string[] allowedExtensions = { ".jpg", ".jpeg", ".png" };
            if (request.Name == null || request.Name.Equals(string.Empty))
            {
                return BadRequest("د جنس نوم حتمي دی");
            }
            else if (request.Code == null || request.Code.Equals(string.Empty))
            {
                return BadRequest("جنس کوډ حتمي دی.");
            }
            else if (request.CategoryId == 0)
            {
                return BadRequest("کټیګوري حتمي ده.");
            }
            else if (request.MainUnitId == 0)
            {
                return BadRequest("عمومي واحد حتمی دی.");
            }
            else if (request.ImageFile != null && !allowedExtensions.Contains(extension))
            {
                return BadRequest("یوازي عکس قبول کیږي!");
            }
            else if (await _context.Items.AnyAsync(x => x.ID != request.Id && x.NativeName == request.Name))
            {
                return BadRequest($"جنس نوم تکراري دی.");
            }
            else if (await _context.Items.AnyAsync(x => x.SKU == request.Name))
            {
                return BadRequest("جنس کوډ تکراري دی.");
            }
            else if (await _context.Items.AnyAsync(x => x.SerialNumber != null && x.ID != request.Id && x.SerialNumber == request.SerialNo))
            {
                return BadRequest("جنس سیریل نمبر تکراري دی.");
            }
            else if (!request.UnitConversions.Any(unit =>
                        // Negative values are never allowed.
                        unit.MainUnitQuantity < 0 ||
                        unit.SubUnitQuantity < 0 ||

                        // Exactly one is zero while the other is positive.
                        (unit.MainUnitQuantity >= 0 && unit.SubUnitQuantity > 0) ||
                        (unit.MainUnitQuantity > 0 && unit.SubUnitQuantity >= 0)
                    ))
            {
                return BadRequest("واحدونه اصلاح کړئ");
            }
            else
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    var getItem = await _context.Items.FindAsync(request.Id);

                    if (request.ImageFile != null)
                    {
                        string fileName = $"{Guid.NewGuid()}{Path.GetExtension(request.ImageFile.FileName)}";
                        var path = Path.Combine(_environemnt.WebRootPath, "Items", fileName);

                        await using var stream = new FileStream(path, FileMode.Create);
                        await request.ImageFile.CopyToAsync(stream);
                        getItem.ImageName = fileName;
                    }


                    getItem.NativeName = request.Name;
                    getItem.AliasName = request.SecondName;
                    getItem.CategoryId = request.CategoryId;
                    getItem.CreatedByUserId = user;
                    getItem.CreationDate = DateTime.Now;
                    getItem.Description = request.Description;
                    getItem.IsActive = true;
                    getItem.MinimumQuantity = request.MinQuantity;
                    getItem.SerialNumber = request.SerialNo;
                    getItem.SKU = request.Code;
                    getItem.UnitId = request.MainUnitId;
                    
                    await _context.SaveChangesAsync();

                    foreach (var unit in request.UnitConversions)
                    {
                        // Find this conversion only for the current item.
                        var conversion = await _context.UnitConversion
                            .FirstOrDefaultAsync(x =>
                                x.ID == unit.Id &&
                                x.ItemID == request.Id);

                        // Main unit must always be 1 : 1.
                        var isMainUnit = unit.SubUnitId == request.MainUnitId;

                        if (conversion == null)
                        {
                            // No existing record: add a new one when needed.
                            conversion = new UnitConversion
                            {
                                ItemID = request.Id,
                                SubUnitID = unit.SubUnitId,
                                MainUnitId = request.MainUnitId,
                                CreatedByUserId = user,
                                CreationDate = DateTime.Now
                            };

                            await _context.UnitConversion.AddAsync(conversion);
                        }

                        // Existing record or new record: update its values.
                        conversion.MainUnitId = request.MainUnitId;
                        conversion.Remarks = unit.Remarks;

                        if (isMainUnit)
                        {
                            conversion.MainAmount = 1;
                            conversion.SubAmount = 1;
                            conversion.ExchangedAmount = 1;
                        }
                        else
                        {
                            conversion.MainAmount = unit.MainUnitQuantity;
                            conversion.SubAmount = unit.SubUnitQuantity;

                            conversion.ExchangedAmount = unit.MainUnitQuantity == 0
                                ? 0
                                : unit.SubUnitQuantity / unit.MainUnitQuantity;
                        }
                    }
                    await _context.UserHistories.AddAsync(new Models.Identity.UserHistory()
                    {
                        CreatedByUserId = user,
                        CreationDate = DateTime.Now,
                        Details = $"د {getItem.NativeName} په نوم جنس تغیر سو.",
                        ModelName = "اجناس"
                    });
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                    return Ok();
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(ex.Message);
                }
            }

        }

        [HttpGet("GetItemsList")]
        public async Task<ActionResult> GetItemsList()
        {
            var getData = (await _context.Items
                .Include(x => x.Category)
                .Include(x => x.Unit)
                .ToArrayAsync())
                    .Select(i => new ItemsViewModel()
                    {
                        Id = i.ID,
                        Name = i.NativeName,
                        SecondName = i.AliasName,
                        Code = i.SKU,
                        SerialNo = i.SerialNumber,
                        Description = i.Description,
                        MinQuantity = i.MinimumQuantity,
                        CategoryId = i.CategoryId,
                        CategoryName = i.Category.Name,
                        MainUnitId = i.UnitId,
                        MainUnitName = i.Unit.Name,
                        Image = i.ImageName,
                        IsActive = i.IsActive
                    }).ToList();
            return Ok(getData);
        }

        [HttpGet("GetActiveItemsList")]
        public async Task<ActionResult> GetActiveItemsList()
        {
            var getData = (await _context.Items
                .Include(x => x.Category)
                .Include(x => x.Unit)
                .Where(x => x.IsActive)
                .ToArrayAsync())
                    .Select(i => new 
                    {
                        Id = i.ID,
                        Name = i.NativeName
                    }).ToList();
            return Ok(getData);
        }

        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Stock)]

        [HttpPut("ChangeItemActivation/{id}")]
        public async Task<ActionResult> ChangeItemActivation(int id)
        {
            var user = _accessor.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier).Value;
            if (!await _context.Items.AnyAsync(x => x.ID == id))
            {
                return BadRequest("جنس نه دی موجود!");
            }
            else
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    var item = await _context.Items.FindAsync(id);
                    item.IsActive = !item.IsActive;
                    await _context.UserHistories.AddAsync(new Models.Identity.UserHistory()
                    {
                        CreatedByUserId = user,
                        CreationDate = DateTime.Now,
                        Details = $"د {item.NativeName} په نوم جنس فعالیت تغیر کړل سو.",
                        ModelName = "اجناس"
                    });
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                    return Ok();
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(ex.Message);
                }
            }
        }

        [HttpGet("HasStock/{id}")]
        public async Task<ActionResult> HasStock(int id)
        {
            if (!await _context.Items.AnyAsync(x => x.ID == id))
            {
                return BadRequest("جنس نه دی موجود");
            }
            else
            {
                if (!await _context.StockBalances.AnyAsync(x => x.ItemID == id))
                {
                    return Ok(true);
                }
                else
                {
                    return BadRequest(false);
                }
            }
        }

        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Stock)]

        [HttpPost("NewItemStockEntry")]
        public async Task<ActionResult> NewItemStockEntry(List<StockItemRequestViewModel> request)
        {
            string user = _accessor.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier).Value;
            if (request == null || request.Count == 0)
            {
                return BadRequest("خالي لیست نه ثبت کیږي");
            }
            else if (!await _context.Items.AnyAsync(x => request.Select(i => i.ItemId).Contains( x.ID)))
            {
                return BadRequest("هیله ده اجناس اصلاح کړئ!");
            }
            else if (!await _context.UnitConversion
                            .AnyAsync(u => 
                            request.Select(x => x.UnitId).Contains(u.ID) && 
                            request.Select(x => x.ItemId).Contains(u.ItemID)))
            {
                return BadRequest("هیله ده واحدونه اصلاح کړئ!");
            }
            else if (!await _context.WareHouses.AnyAsync(s => request.Select(w => w.StockId).Contains(s.ID)))
            {
                return BadRequest("هیله ده ګدامونه اصلاح کړی!");
            }
            else
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    foreach (var item in request)
                    {
                        DateTime date = item.CreationDate.Date == DateTime.Now.Date ? DateTime.Now : item.CreationDate;
                        var itemUnit = await _context.UnitConversion.FindAsync(item.UnitId);
                        decimal calculatedQuantity = Math.Round(item.Quantity / itemUnit.ExchangedAmount, Defaults.DefaultDecimals);
                        var currentStockItem = await _context.StockBalances.FirstOrDefaultAsync(x => x.ItemID == item.ItemId && x.WarehouseID == item.StockId);
                        decimal basePrice = 0;
                        if (item.BaseCurrencyPurchasePrice > 0)
                        {
                            basePrice = Math.Round(item.BaseCurrencyPurchasePrice / itemUnit.MainAmount, Defaults.DefaultDecimals);
                        }
                        
                        var newEntry = await _context.StockBalances.AddAsync(new StockBalance()
                        {
                            CreatedByUserId = user,
                            ItemID = item.ItemId,
                            Quantity = calculatedQuantity,
                            CreationDate = date,
                            WarehouseID = item.StockId,
                            Remarks = item.Remarks, 
                            PurchaseBaseCurrencyPrice = basePrice
                        });
                        await _context.SaveChangesAsync();
                        currentStockItem = newEntry.Entity;
                        
                        await _context.StockTransactions.AddAsync(new StockTransactions()
                        {
                            CreatedByUserId = user,
                            CreationDate = date,
                            Quantity = item.Quantity,
                            Remarks = item.Remarks,
                            StockBalanceID = currentStockItem.ID,
                            TransactionID = 1,
                            UnitID = item.UnitId,
                        });
                    }
                    
                    await _context.UserHistories.AddAsync(new Models.Identity.UserHistory()
                    {
                        CreatedByUserId = user,
                        CreationDate = DateTime.Now,
                        Details = "د جنس لپاره ابتدائی موجودي، ثبت سوه.",
                        ModelName = "اجناس"
                    });
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                    return Ok();
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(ex.Message);
                }
            }
        }

        [HttpGet("GetStockItems")]
        public async Task<ActionResult> GetStockItems()
        {
            var data = (await _context.StockBalances
                        .Include(x => x.Item)
                        .ThenInclude(x => x.Unit)
                        .Include(x => x.Warehouse)
                        .Where(x => x.Quantity > 0)
                        .ToArrayAsync())
                        .GroupBy(x => new
                        {
                            x.ItemID, x.WarehouseID
                        })
                        .Select(x => new StockItemsViewModel()
                        {
                            Id = x.First().ID,
                            ItemID = x.First().Item.ID,
                            ItemName = x.First().Item.NativeName,
                            Quantity = x.Sum(s => s.Quantity),
                            StockID = x.First().WarehouseID,
                            StockName = x.First().Warehouse.Name,
                            UnitID = x.First().Item.Unit.ID,
                            UnitName = x.First().Item.Unit.Name,
                            PurchaseBaseCurrencyPrice = x.First().PurchaseBaseCurrencyPrice
                        }).ToList();
            return Ok(data);
        }
        

        [HttpGet("GetStockItemsDetailed")]
        public async Task<ActionResult> GetStockItemsDetailed()
        {
            var data = (await _context.StockBalances
                        .Include(x => x.Item)
                        .ThenInclude(x => x.Unit)
                        .Include(x => x.Warehouse)
                        .Where(x => x.Quantity > 0)
                        .ToArrayAsync())
                        .Select(x => new StockItemsViewModel()
                        {
                            Id = x.ID,
                            ItemID = x.Item.ID,
                            ItemName = x.Item.NativeName,
                            Quantity = x.Quantity,
                            StockID = x.WarehouseID,
                            StockName = x.Warehouse.Name,
                            UnitID = x.Item.Unit.ID,
                            UnitName = x.Item.Unit.Name,
                            PurchaseBaseCurrencyPrice = x.PurchaseBaseCurrencyPrice
                        }).ToList();
            return Ok(data);
        }
        
        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Stock)]
        
        [HttpPost("SaveStockExchange")]
        public async Task<ActionResult> SaveStockExchange(StockItemsViewModel request)
        {
            string user = _accessor.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier).Value;
            if (request == null)
            {
                return BadRequest("خالي لیست نه ثبت کیږي");
            }
            else if (!await _context.StockBalances.AnyAsync(x => x.ID == request.Id))
            {
                return BadRequest("هیله ده جنس انتخاب کړئ!");
            }
            else if(!await _context.UnitConversion.AnyAsync(u => u.ID == request.UnitID))
            {
                return BadRequest("هیله ده صحیح واحد انتخاب کړئ!");
            }
            else if (!await _context.WareHouses.AnyAsync(s => s.ID == request.StockID))
            {
                return BadRequest("هیله ده صحیح ګدام انتخاب کړئ!");
            }
            else
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    DateTime date = request.CreationDate.Date == DateTime.Now.Date ? DateTime.Now : request.CreationDate;
                    var itemUnit = await _context.UnitConversion.FindAsync(request.UnitID);
                    decimal calculatedQuantity = Math.Round(request.Quantity / itemUnit.ExchangedAmount, Defaults.DefaultDecimals);
                    var stockItem = await _context.StockBalances.FindAsync(request.Id);

                    if (stockItem.Quantity < calculatedQuantity)
                    {
                        return BadRequest("د جنس د انتقال لپاره په کافي اندازه تعداد نسته");
                    }
                   
                   
                    stockItem.Quantity -= calculatedQuantity;
                    
                    var toStockNewEntry = await _context.StockBalances.AddAsync(new StockBalance()
                    {
                        CreatedByUserId = user,
                        ItemID = stockItem.ItemID,
                        Quantity = calculatedQuantity,
                        CreationDate = date,
                        WarehouseID = request.StockID,
                        Remarks = request.Remarks, 
                        PurchaseBaseCurrencyPrice = stockItem.PurchaseBaseCurrencyPrice
                    });
                    await _context.SaveChangesAsync();

                    await _context.StockTransactions.AddAsync(new StockTransactions()
                    {
                        CreatedByUserId = user,
                        CreationDate = date,
                        Quantity = request.Quantity,
                        Remarks = request.Remarks,
                        StockBalanceID = stockItem.ID,
                        TransactionID = 4, 
                        UnitID = request.UnitID,
                    });

                    await _context.StockTransactions.AddAsync(new StockTransactions()
                    {
                        CreatedByUserId = user,
                        CreationDate = date,
                        Quantity = request.Quantity,
                        Remarks = request.Remarks,
                        StockBalanceID = toStockNewEntry.Entity.ID,
                        TransactionID = 12, 
                        UnitID = request.UnitID
                    });
                    
                    
                    await _context.UserHistories.AddAsync(new Models.Identity.UserHistory()
                    {
                        CreatedByUserId = user,
                        CreationDate = DateTime.Now,
                        Details = "د جنس لپاره موجودي تبادله، ثبت سوه.",
                        ModelName = "اجناس"
                    });
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                    return Ok();
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(ex.Message);
                }
            }
        }
        
        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Stock)]
        
        [HttpPost("ExportOrDemageItem")]
        public async Task<ActionResult> ExportOrDemageItem(StockItemsViewModel request)
        {
            string user = _accessor.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier).Value;
            if (request == null)
            {
                return BadRequest("خالي لیست نه ثبت کیږي");
            }
            else if (!await _context.StockBalances.AnyAsync(s => s.ID == request.Id))
            {
                return BadRequest("هیله ده صحیح جنس انتخاب کړئ!");
            }
            else if(!await _context.UnitConversion.AnyAsync(u => u.ID == request.UnitID))
            {
                return BadRequest("هیله ده صحیح واحد انتخاب کړئ!");
            }
            else
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    DateTime date = request.CreationDate.Date == DateTime.Now.Date ? DateTime.Now : request.CreationDate;
                    var itemUnit = await _context.UnitConversion.FindAsync(request.UnitID);
                    decimal calculatedQuantity = Math.Round(request.Quantity / itemUnit.ExchangedAmount, Defaults.DefaultDecimals);
                    var stockItem = await _context.StockBalances.FindAsync(request.Id);

                    if (stockItem.Quantity < calculatedQuantity)
                    {
                        return BadRequest("د جنس د انتقال لپاره په کافي اندازه تعداد نسته");
                    }
                   
                    
                    stockItem.Quantity -= calculatedQuantity;

                    await _context.StockTransactions.AddAsync(new StockTransactions()
                    {
                        CreatedByUserId = user,
                        CreationDate = date,
                        Quantity = request.Quantity,
                        Remarks = request.Remarks,
                        StockBalanceID = stockItem.ID,
                        TransactionID = request.TransactionType, // Assuming 4 is the ID for stock exchange
                        UnitID = request.UnitID,
                    });
                    
                    
                    await _context.UserHistories.AddAsync(new Models.Identity.UserHistory()
                    {
                        CreatedByUserId = user,
                        CreationDate = DateTime.Now,
                        Details = "د جنس لپاره موجودي تبادله، ثبت سوه.",
                        ModelName = "اجناس"
                    });
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                    return Ok();
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(ex.Message);
                }
            }
        }

        [HttpGet("StockTransactionsHistory")]
        public async Task<ActionResult> StockTransactionsHistory([FromQuery] int[] itemIds, [FromQuery] int[] stockIds, [FromQuery] int[] transactionTypeIds,[FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
        {
            if (itemIds?.Length > 0 &&
                !await _context.StockTransactions.Include(x => x.StockBalance).AnyAsync(x => itemIds.Contains(x.StockBalance.ItemID)))
            {
                return BadRequest("صحیح اجناس انتخاب کړئ");
            }
            else if(transactionTypeIds?.Length > 0 && 
                !await _context.StockTransactionTypes.AnyAsync(x => transactionTypeIds.Contains(x.ID)))
            {
                return BadRequest("هیله ده صحیح دعملېې ډول انتخاب کړئ");
            }
            else if (stockIds?.Length > 0 && !await _context.WareHouses.AnyAsync(x => stockIds.Contains(x.ID)))
            {
                return BadRequest("صحیح ګدام انتخاب کړئ");
            }
            else if (startDate > endDate)
            {
                return BadRequest("نېټې اصلاح کړئ");
            }
            else
            {
                List<StockTransactionsViewModel> data = null;
                // only items with dates
                if (itemIds?.Length > 0 && stockIds?.Length == 0 && transactionTypeIds.Length == 0)
                {
                    data = [.. (await _context.StockTransactions
                                    .Include(x => x.StockBalance)
                                    .ThenInclude(x => x.Item)
                                    .Include(x => x.StockBalance.Warehouse)
                                    .Include(x => x.Transaction)
                                    .Include(x => x.Unit)
                                    .ThenInclude(x => x.SubUnit)
                                    .Where(x => x.CreationDate.Date >= startDate && x.CreationDate.Date <= endDate && itemIds.Contains(x.StockBalance.Item.ID))
                                    .OrderByDescending(x => x.CreationDate)
                                    .ToArrayAsync())
                            .Select(x => new StockTransactionsViewModel(){
                                Date = x.CreationDate,
                                Description = x.Remarks,
                                Id = x.ID,
                                Name = x.StockBalance.Item.NativeName,
                                Quantity = x.Quantity,
                                TransactionTypeName = x.Transaction.Name,
                                UnitName = x.Unit.SubUnit.Name,
                                WarehouseName = x.StockBalance.Warehouse.Name
                            })];
                }
                // only stock with dates
                else if (itemIds?.Length == 0 && stockIds?.Length > 0 && transactionTypeIds.Length == 0)
                {
                    data = [.. (await _context.StockTransactions
                                    .Include(x => x.StockBalance)
                                    .ThenInclude(x => x.Item)
                                    .Include(x => x.StockBalance.Warehouse)
                                    .Include(x => x.Transaction)
                                    .Include(x => x.Unit)
                                    .ThenInclude(x => x.SubUnit)
                                    .Where(x => x.CreationDate.Date >= startDate && x.CreationDate.Date <= endDate && stockIds.Contains(x.StockBalance.Warehouse.ID))
                                    .OrderByDescending(x => x.CreationDate)
                                    .ToArrayAsync())
                            .Select(x => new StockTransactionsViewModel(){
                                Date = x.CreationDate,
                                Description = x.Remarks,
                                Id = x.ID,
                                Name = x.StockBalance.Item.NativeName,
                                Quantity = x.Quantity,
                                TransactionTypeName = x.Transaction.Name,
                                UnitName = x.Unit.SubUnit.Name,
                                WarehouseName = x.StockBalance.Warehouse.Name
                            })];
                }
                // only transaction type with dates
                else if (itemIds?.Length == 0 && stockIds?.Length == 0 && transactionTypeIds.Length > 0)
                {
                    data = [.. (await _context.StockTransactions
                                    .Include(x => x.StockBalance)
                                    .ThenInclude(x => x.Item)
                                    .Include(x => x.StockBalance.Warehouse)
                                    .Include(x => x.Transaction)
                                    .Include(x => x.Unit)
                                    .ThenInclude(x => x.SubUnit)
                                    .Where(x => x.CreationDate.Date >= startDate && x.CreationDate.Date <= endDate && transactionTypeIds.Contains(x.Transaction.ID))
                                    .OrderByDescending(x => x.CreationDate)
                                    .ToArrayAsync())
                            .Select(x => new StockTransactionsViewModel(){
                                Date = x.CreationDate,
                                Description = x.Remarks,
                                Id = x.ID,
                                Name = x.StockBalance.Item.NativeName,
                                Quantity = x.Quantity,
                                TransactionTypeName = x.Transaction.Name,
                                UnitName = x.Unit.SubUnit.Name,
                                WarehouseName = x.StockBalance.Warehouse.Name
                            })];
                }
                // items and stocks with dates
                else if (itemIds?.Length > 0 && stockIds?.Length > 0 && transactionTypeIds.Length == 0)
                {
                    data = [.. (await _context.StockTransactions
                                    .Include(x => x.StockBalance)
                                    .ThenInclude(x => x.Item)
                                    .Include(x => x.StockBalance.Warehouse)
                                    .Include(x => x.Transaction)
                                    .Include(x => x.Unit)
                                    .ThenInclude(x => x.SubUnit)
                                    .Where(x => x.CreationDate.Date >= startDate && x.CreationDate.Date <= endDate && itemIds.Contains(x.StockBalance.Item.ID) && stockIds.Contains(x.StockBalance.Warehouse.ID))
                                    .OrderByDescending(x => x.CreationDate)
                                    .ToArrayAsync())
                            .Select(x => new StockTransactionsViewModel(){
                                Date = x.CreationDate,
                                Description = x.Remarks,
                                Id = x.ID,
                                Name = x.StockBalance.Item.NativeName,
                                Quantity = x.Quantity,
                                TransactionTypeName = x.Transaction.Name,
                                UnitName = x.Unit.SubUnit.Name,
                                WarehouseName = x.StockBalance.Warehouse.Name
                            })];
                }
                // items and transactions with dates
                else if (itemIds?.Length > 0 && stockIds?.Length == 0 && transactionTypeIds.Length > 0)
                {
                    data = [.. (await _context.StockTransactions
                                    .Include(x => x.StockBalance)
                                    .ThenInclude(x => x.Item)
                                    .Include(x => x.StockBalance.Warehouse)
                                    .Include(x => x.Transaction)
                                    .Include(x => x.Unit)
                                    .ThenInclude(x => x.SubUnit)
                                    .Where(x => x.CreationDate.Date >= startDate && x.CreationDate.Date <= endDate && itemIds.Contains(x.StockBalance.Item.ID) && transactionTypeIds.Contains(x.Transaction.ID))
                                    .OrderByDescending(x => x.CreationDate)
                                    .ToArrayAsync())
                            .Select(x => new StockTransactionsViewModel(){
                                Date = x.CreationDate,
                                Description = x.Remarks,
                                Id = x.ID,
                                Name = x.StockBalance.Item.NativeName,
                                Quantity = x.Quantity,
                                TransactionTypeName = x.Transaction.Name,
                                UnitName = x.Unit.SubUnit.Name,
                                WarehouseName = x.StockBalance.Warehouse.Name
                            })];
                }
                // stocks and transactions with dates
                else if (itemIds?.Length == 0 && stockIds?.Length > 0 && transactionTypeIds.Length > 0)
                {
                    data = [.. (await _context.StockTransactions
                                    .Include(x => x.StockBalance)
                                    .ThenInclude(x => x.Item)
                                    .Include(x => x.StockBalance.Warehouse)
                                    .Include(x => x.Transaction)
                                    .Include(x => x.Unit)
                                    .ThenInclude(x => x.SubUnit)
                                    .Where(x => x.CreationDate.Date >= startDate && x.CreationDate.Date <= endDate && stockIds.Contains(x.StockBalance.Warehouse.ID) && transactionTypeIds.Contains(x.Transaction.ID))
                                    .OrderByDescending(x => x.CreationDate)
                                    .ToArrayAsync())
                            .Select(x => new StockTransactionsViewModel(){
                                Date = x.CreationDate,
                                Description = x.Remarks,
                                Id = x.ID,
                                Name = x.StockBalance.Item.NativeName,
                                Quantity = x.Quantity,
                                TransactionTypeName = x.Transaction.Name,
                                UnitName = x.Unit.SubUnit.Name,
                                WarehouseName = x.StockBalance.Warehouse.Name
                            })];
                }
                // stocks and transactions and items with dates
                else if (itemIds?.Length > 0 && stockIds?.Length > 0 && transactionTypeIds.Length > 0)
                {
                    data = [.. (await _context.StockTransactions
                                    .Include(x => x.StockBalance)
                                    .ThenInclude(x => x.Item)
                                    .Include(x => x.StockBalance.Warehouse)
                                    .Include(x => x.Transaction)
                                    .Include(x => x.Unit)
                                    .ThenInclude(x => x.SubUnit)
                                    .Where(x => x.CreationDate.Date >= startDate && x.CreationDate.Date <= endDate && itemIds.Contains(x.StockBalance.Item.ID) && stockIds.Contains(x.StockBalance.Warehouse.ID) && transactionTypeIds.Contains(x.Transaction.ID))
                                    .OrderByDescending(x => x.CreationDate)
                                    .ToArrayAsync())
                            .Select(x => new StockTransactionsViewModel(){
                                Date = x.CreationDate,
                                Description = x.Remarks,
                                Id = x.ID,
                                Name = x.StockBalance.Item.NativeName,
                                Quantity = x.Quantity,
                                TransactionTypeName = x.Transaction.Name,
                                UnitName = x.Unit.SubUnit.Name,
                                WarehouseName = x.StockBalance.Warehouse.Name
                            })];
                }
                else {
                    data = (await _context.StockTransactions
                                    .Include(x => x.StockBalance)
                                    .ThenInclude(x => x.Item)
                                    .Include(x => x.StockBalance.Warehouse)
                                    .Include(x => x.Transaction)
                                    .Include(x => x.Unit)
                                    .ThenInclude(x => x.SubUnit)
                                    .Where(x => x.CreationDate.Date >= startDate && x.CreationDate.Date <= endDate)
                                    .ToArrayAsync())
                            .Select(x => new StockTransactionsViewModel(){
                                Date = x.CreationDate,
                                Description = x.Remarks,
                                Id = x.ID,
                                Name = x.StockBalance.Item.NativeName,
                                Quantity = x.Quantity,
                                TransactionTypeName = x.Transaction.Name,
                                UnitName = x.Unit.SubUnit.Name,
                                WarehouseName = x.StockBalance.Warehouse.Name
                            }).ToList();
                }
                return Ok(data);
            }
        }
        
        [HttpGet("GetStockMinItems")]
        public async Task<ActionResult> GetStockMinItems()
        {
            var data = (await _context.StockBalances
                        .Include(x => x.Item)
                        .ThenInclude(x => x.Unit)
                        .Include(x => x.Warehouse)
                        .Where(x => x.Quantity > 0 && x.Item.MinimumQuantity > 0 && x.Item.MinimumQuantity >= x.Quantity)
                        .ToArrayAsync())
                        .Select(x => new StockItemsViewModel()
                        {
                            Id = x.ID,
                            ItemID = x.Item.ID,
                            ItemName = x.Item.NativeName,
                            Quantity = x.Quantity,
                            MinQuantity = x.Item.MinimumQuantity,
                            StockID = x.WarehouseID,
                            StockName = x.Warehouse.Name,
                            UnitID = x.Item.Unit.ID,
                            UnitName = x.Item.Unit.Name
                        }).ToList();
            return Ok(data);
        }
        #endregion

        [HttpGet("GetStockOutageActionTypes")]
        public async Task<ActionResult> GetStockOutageActionTypes()
        {
            int[] types = [3, 9];
            var actionTypes = await _context.StockTransactionTypes.Where(x => types.Contains(x.ID)).ToListAsync();
            return Ok(actionTypes);
        }

        [HttpGet("GetStockTransactionTypes")]
        public async Task<ActionResult> GetStockTransactionTypes()
        {
            return Ok(
                await _context.StockTransactionTypes.ToListAsync()
            );
        }
    }
}

