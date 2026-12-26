using AccountingSystem.Data;
using AccountingSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Security.Cryptography.Xml;

namespace AccountingSystem.Controllers.ApiControllers
{
    [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Finance)]
    [Route("api/[controller]")]
    [ApiController]
    public class JournalController(ApplicationDbContext context, IHttpContextAccessor accessor, IWebHostEnvironment environment) : ControllerBase
    {
        private readonly ApplicationDbContext _context = context;
        private readonly IHttpContextAccessor _accessor = accessor;
        private readonly IWebHostEnvironment _environemnt = environment;

        [HttpGet("GetTodayJournal")]
        public async Task<ActionResult> GetTodayJournal()
        {
            var data = (await _context.JournalEntries
                        .Include(x => x.AccountBalance.Account)
                        .Include(x => x.AccountBalance.Currency)
                        .Include(x => x.TransactionType)
                        .Where(x => x.CreationDate.Date == DateTime.Today.Date)
                        .ToArrayAsync())
                        .Select(x => new JournalViewModel()
                        {
                            AccountName = x.AccountBalance.Account.Name,
                            Balance = x.Balance,
                            Credit = x.Credit,
                            Debit = x.Debit,
                            CurrencyName = x.AccountBalance.Currency.CurrencyName,
                            Date = x.CreationDate,
                            Photo = x.ChequePhoto,
                            Remarks = x.Remarks,
                            TransactionTypeName = x.TransactionType.TypeName
                        }).ToList();
            return Ok(data);
        }

        [HttpGet("GetJournalReport")]
        public async Task<ActionResult> GetJournalReport(DateTime startDate, DateTime endDate, int? accountId, int? currencyId)
        {
            var data = new List<JournalViewModel>();
            if ((accountId.HasValue && accountId > 0) && currencyId == 0)
            {
                data = (await _context.JournalEntries
                        .Include(x => x.AccountBalance.Account)
                        .Include(x => x.AccountBalance.Currency)
                        .Include(x => x.TransactionType)
                        .Where(x => x.CreationDate.Date >= startDate.Date && x.CreationDate.Date <= endDate.Date && x.AccountBalance.AccountID == accountId)
                        .ToArrayAsync())
                        .Select(x => new JournalViewModel()
                        {
                            AccountName = x.AccountBalance.Account.Name,
                            Balance = x.Balance,
                            Credit = x.Credit,
                            Debit = x.Debit,
                            CurrencyName = x.AccountBalance.Currency.CurrencyName,
                            Date = x.CreationDate,
                            Photo = x.ChequePhoto,
                            Remarks = x.Remarks,
                            TransactionTypeName = x.TransactionType.TypeName
                        }).ToList();
            }
            else if ((currencyId.HasValue && currencyId > 0) && accountId == 0)
            {
                data = (await _context.JournalEntries
                        .Include(x => x.AccountBalance.Account)
                        .Include(x => x.AccountBalance.Currency)
                        .Include(x => x.TransactionType)
                        .Where(x => x.CreationDate.Date >= startDate.Date && x.CreationDate.Date <= endDate.Date && x.AccountBalance.CurrencyID == currencyId)
                        .ToArrayAsync())
                        .Select(x => new JournalViewModel()
                        {
                            AccountName = x.AccountBalance.Account.Name,
                            Balance = x.Balance,
                            Credit = x.Credit,
                            Debit = x.Debit,
                            CurrencyName = x.AccountBalance.Currency.CurrencyName,
                            Date = x.CreationDate,
                            Photo = x.ChequePhoto,
                            Remarks = x.Remarks,
                            TransactionTypeName = x.TransactionType.TypeName
                        }).ToList();
            }
            else if (accountId.HasValue && accountId > 0 && currencyId.HasValue && currencyId > 0)
            {
                data = (await _context.JournalEntries
                        .Include(x => x.AccountBalance.Account)
                        .Include(x => x.AccountBalance.Currency)
                        .Include(x => x.TransactionType)
                        .Where(x => x.CreationDate.Date >= startDate.Date && x.CreationDate.Date <= endDate.Date && x.AccountBalance.AccountID == accountId && x.AccountBalance.CurrencyID == currencyId)
                        .ToArrayAsync())
                        .Select(x => new JournalViewModel()
                        {
                            AccountName = x.AccountBalance.Account.Name,
                            Balance = x.Balance,
                            Credit = x.Credit,
                            Debit = x.Debit,
                            CurrencyName = x.AccountBalance.Currency.CurrencyName,
                            Date = x.CreationDate,
                            Photo = x.ChequePhoto,
                            Remarks = x.Remarks,
                            TransactionTypeName = x.TransactionType.TypeName
                        }).ToList();
            }
            else
            {
                data = (await _context.JournalEntries
                        .Include(x => x.AccountBalance.Account)
                        .Include(x => x.AccountBalance.Currency)
                        .Include(x => x.TransactionType)
                        .Where(x => x.CreationDate.Date >= startDate.Date && x.CreationDate.Date <= endDate.Date)
                        .ToArrayAsync())
                        .Select(x => new JournalViewModel()
                        {
                            AccountName = x.AccountBalance.Account.Name,
                            Balance = x.Balance,
                            Credit = x.Credit,
                            Debit = x.Debit,
                            CurrencyName = x.AccountBalance.Currency.CurrencyName,
                            Date = x.CreationDate,
                            Photo = x.ChequePhoto,
                            Remarks = x.Remarks,
                            TransactionTypeName = x.TransactionType.TypeName
                        }).ToList();
            }
            return Ok(data);
        }

        [HttpPost("NewJournalEntry")]
        public async Task<ActionResult> NewJournalEntry(JournalEntryRequestModel request)
        {
            string user = _accessor.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier).Value;
            string extension = request.Image != null ? Path.GetExtension(request.Image.FileName).ToLowerInvariant() : "";
            string[] allowedExtensions = [".jpg", ".jpeg", ".png"];
            int[] debitAccountTypeIds = [1, 2, 3, 4, 5, 6, 8, 9];
            int[] creditAccountTypeIds = [1, 2, 3, 4, 5, 7, 8, 9];
            if (!await _context.Currencies.AnyAsync(x => x.ID == request.DebitCurrencyId))
            {
                return BadRequest("بردګي اسعار نه دي مو جود");
            }
            else if (!await _context.Currencies.AnyAsync(x => x.ID == request.CreditCurrencyId))
            {
                return BadRequest("رسیدګي اسعار نه دي مو جود");
            }
            else if (!await _context.Accounts.AnyAsync(x => x.ID == request.CreditAccountId))
            {
                return BadRequest("بردګي حساب نه دي مو جود");
            }
            else if (!await _context.Accounts.AnyAsync(x => x.ID == request.DebitAccountId))
            {
                return BadRequest("رسیدګي حساب نه دي مو جود");
            }
            else if(!await _context.Accounts.AnyAsync(x => debitAccountTypeIds.Contains(x.AccountTypeID)))
            {
                return BadRequest("هیله ده صحیح بردګي حساب انتخاب کړئ");
            }
            else if (!await _context.Accounts.AnyAsync(x => creditAccountTypeIds.Contains(x.AccountTypeID)))
            {
                return BadRequest("هیله ده صحیح رسیدګي حساب انتخاب کړئ");
            }
            else if (request.Amount <= 0)
            {
                return BadRequest("مبلغ باید له صفر څخه لوړ وي");
            }
            else if (request.Remarks == "" || request.Remarks == null)
            {
                return BadRequest("تشریحات ضروري دي");
            }
            else if (request.Image != null && !allowedExtensions.Contains(extension))
            {
                return BadRequest("یوازي عکس قبول کیږي!");
            }
            else if (request.DebitCurrencyId == request.CreditCurrencyId && request.CreditAccountId == request.DebitAccountId)
            {
                return BadRequest("ستاسو معامله ناسمه ده");
            }
            else
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    DateTime date = request.Date == DateTime.Now.Date ? DateTime.Now : request.Date;
                    string fileName = "";
                    if (request.Image != null)
                    {
                        fileName = $"{Guid.NewGuid()}{Path.GetExtension(request.Image.FileName)}";
                        var path = Path.Combine(_environemnt.WebRootPath, "Journal", fileName);

                        await using var stream = new FileStream(path, FileMode.Create);
                        await request.Image.CopyToAsync(stream);
                    }
                    var creditAccount = await _context.Accounts.FirstOrDefaultAsync(x => x.ID == request.CreditAccountId);
                    var debitAccount = await _context.Accounts.FirstOrDefaultAsync(x => x.ID == request.DebitAccountId);
                    var isShareRelated = creditAccount.AccountTypeID == 8 || debitAccount.AccountTypeID == 8;

                    var creditAccountBalance = await _context.AccountBalances.FirstOrDefaultAsync(x => x.CurrencyID == request.CreditCurrencyId && x.AccountID == request.CreditAccountId);
                    var debitAccountBalance = await _context.AccountBalances.FirstOrDefaultAsync(x => x.CurrencyID == request.DebitCurrencyId && x.AccountID == request.DebitAccountId);

                    var creditCurrencyConversion = await _context.CurrencyExchanges.OrderByDescending(z => z.ID).FirstOrDefaultAsync(x => x.SubCurrencyID == request.CreditCurrencyId);
                    var debitCurrencyConversion = await _context.CurrencyExchanges.OrderByDescending(z => z.ID).FirstOrDefaultAsync(x => x.SubCurrencyID == request.DebitCurrencyId);

                    dynamic trnsactionType = DefineTransactionType(request.DebitAccountId, request.CreditAccountId, debitAccount.AccountTypeID, creditAccount.AccountTypeID);

                    decimal exchangeRate = (debitCurrencyConversion == null ? 1 : debitCurrencyConversion.CurrencyExchangeRate) / (creditCurrencyConversion == null ? 1 : creditCurrencyConversion.CurrencyExchangeRate);
                    decimal calcualtedCreditAmount = Math.Round(request.Amount / exchangeRate, Defaults.DefaultDecimals);

                    if (creditAccountBalance == null)
                    {
                        var newAccount  = await _context.AccountBalances.AddAsync(new Models.Accounts.AccountBalance()
                        {
                            AccountID = request.CreditAccountId,
                            CreatedByUserId = user,
                            CreationDate = DateTime.Now,
                            CurrencyID = request.CreditCurrencyId
                        });
                        await _context.SaveChangesAsync();
                        creditAccountBalance = newAccount.Entity;
                    }
                    if (debitAccountBalance == null) {
                        var newAccount = await _context.AccountBalances.AddAsync(new Models.Accounts.AccountBalance()
                        {
                            AccountID = request.DebitAccountId,
                            CreatedByUserId = user,
                            CreationDate = DateTime.Now,
                            CurrencyID = request.DebitCurrencyId
                        });
                        await _context.SaveChangesAsync();
                        debitAccountBalance = newAccount.Entity;
                    }
                    // entry for debit
                    debitAccountBalance.Balance -= request.Amount;
                    await _context.JournalEntries.AddAsync(new Models.Accounting.JournalEntry()
                    {
                        AccountBalanceID = debitAccountBalance.ID,
                        Balance = debitAccountBalance.Balance,
                        CreatedByUserId = user,
                        CreationDate = date,
                        Debit = request.Amount,
                        Remarks = request.Remarks,
                        TransactionTypeID = trnsactionType.DTT,
                        IsShareRelated = isShareRelated,
                        ChequePhoto = fileName
                    });

                    if(debitAccount.AccountTypeID == 6)
                    {
                        debitAccountBalance.Balance += request.Amount;
                        await _context.JournalEntries.AddAsync(new Models.Accounting.JournalEntry()
                        {
                            AccountBalanceID = debitAccountBalance.ID,
                            Balance = debitAccountBalance.Balance,
                            CreatedByUserId = user,
                            CreationDate = date,
                            Credit = request.Amount,
                            Remarks = request.Remarks,
                            TransactionTypeID = trnsactionType.DTT,
                            IsShareRelated = isShareRelated,
                            ChequePhoto = fileName
                        });
                    }

                    
                    // entry for credit
                    creditAccountBalance.Balance += calcualtedCreditAmount;
                    await _context.JournalEntries.AddAsync(new Models.Accounting.JournalEntry()
                    {
                        AccountBalanceID = creditAccountBalance.ID,
                        Balance = creditAccountBalance.Balance,
                        CreatedByUserId = user,
                        CreationDate = date,
                        Credit = calcualtedCreditAmount,
                        Remarks = request.Remarks,
                        TransactionTypeID = trnsactionType.CTT,
                        IsShareRelated = isShareRelated,
                        ChequePhoto = fileName
                    });

                    if(creditAccount.AccountTypeID == 7)
                    {
                        creditAccountBalance.Balance -= request.Amount;
                        await _context.JournalEntries.AddAsync(new Models.Accounting.JournalEntry()
                        {
                            AccountBalanceID = creditAccountBalance.ID,
                            Balance = creditAccountBalance.Balance,
                            CreatedByUserId = user,
                            CreationDate = date,
                            Debit = calcualtedCreditAmount,
                            Remarks = request.Remarks,
                            TransactionTypeID = trnsactionType.CTT,
                            IsShareRelated = isShareRelated,
                            ChequePhoto = fileName
                        });
                    }
                    await _context.UserHistories.AddAsync(new Models.Identity.UserHistory()
                    {
                        CreatedByUserId = user,
                        CreationDate = DateTime.Now,
                        Details = $"د {debitAccount.Name} څخه {creditAccount.Name} ته {request.Amount} انتقال سو.",
                        ModelName = isShareRelated ? "ونډې" : "نقدي معاملات"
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

        private dynamic DefineTransactionType(int da, int ca, int dat, int cat)
        {
            int[] acts = [1, 2, 3, 4, 5, 8];
            int[] acts13 = [1, 2];
            int[] acts3 = [3, 4, 5, 8, 9];
            int[] act11 = [3, 4, 5, 8];
            if(acts13.Contains(dat) && acts13.Contains(cat) && da == ca)
            {
                return new
                {
                    DTT = 2, CTT = 2
                };
            }
            else if(acts13.Contains(dat) && acts13.Contains(cat) && da != ca)
            {
                if (dat == 1)
                {
                    return new
                    {
                        DTT = 4,
                        CTT = 3
                    };
                }
                else
                {
                    return new
                    {
                        DTT = 3,
                        CTT = 4
                    };
                }
            }
            else if (act11.Contains(dat) && act11.Contains(cat) && da == ca)
            {
                return new
                {
                    DTT = 2,
                    CTT = 2
                };
            }
            else if (act11.Contains(dat) && act11.Contains(cat) && da != ca)
            {
                return new
                {
                    DTT = 11,
                    CTT = 11
                };
            }
            else if(dat == 6 && acts13.Contains(cat))
            {
                return new
                {
                    DTT = 13 , CTT = 13
                };
            }
            else if(acts13.Contains(dat) && cat == 7)
            {
                return new
                {
                    DTT = 14 , CTT = 14
                };
            }
            else if(acts13.Contains(dat) && acts3.Contains(cat))
            {
                return new
                {
                    DTT = 4 , CTT = 3
                };
            }
            else if(acts3.Contains(dat) && acts13.Contains(cat))
            {
                return new
                {
                    DTT = 4, CTT = 3
                };
            }
            else
            {
                return null;
            }
        }
    
        [HttpPost("SaveEmployeeSalery")]
        public async Task<ActionResult> SaveEmployeeSalery(int id, int month, decimal amount, int treasureId, string remarks)
        {
            if(!await _context.Accounts.AnyAsync(x => x.ID == id && x.AccountTypeID == 9))
            {
                return BadRequest("هیله ده د کارمند حساب انتخاب کړئ.");
            }
            else if (!await _context.Accounts.AnyAsync(x => x.ID == treasureId && x.IsActive && x.AccountTypeID == 1))
            {
                return BadRequest("هیله ده خزانه انتخاب کړئ.");
            }
            else if (month < 1 || month > 12)
            {
                return BadRequest("مهرباني وکړئ د میاشتې لپاره صحیح ارزښت ورکړئ.");
            }
            else if (amount < 0)
            {
                return BadRequest("مقدار باید منفي نه وي.");
            }
            else
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    var user = _accessor.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier).Value;
                    var emplyeeAccount = await _context.Accounts.FindAsync(id);
                    if (!await _context.Accounts.AnyAsync(x => x.ID == treasureId && x.IsActive && x.AccountTypeID == 1))
                    {
                        return BadRequest("هیله ده خزانه انتخاب کړئ.");
                    }
                    var mainCurrency = await _context.Currencies.FirstOrDefaultAsync(x => x.IsMainCurrency);
                    if (mainCurrency == null)
                    {
                        return BadRequest("هیله ده اصلي اسعار وټاکئ.");
                    }
                    var treasureAccountBalance = await _context.AccountBalances.FirstOrDefaultAsync(x => x.AccountID == treasureId && x.CurrencyID == mainCurrency.ID);
                    if (amount > (treasureAccountBalance == null ? 0 : treasureAccountBalance.Balance))
                    {
                        return BadRequest("د معاش مقدار د خزانې تر موجودي زیات دی.");
                    }
                    var mainCurrencyAccount = await _context.AccountBalances.FirstOrDefaultAsync(x => x.AccountID == emplyeeAccount.ID && x.CurrencyID == mainCurrency.ID);
                    
                    if(mainCurrencyAccount == null)
                    {
                        var newAccount = await _context.AccountBalances.AddAsync(new Models.Accounts.AccountBalance()
                        {
                            AccountID = emplyeeAccount.ID,
                            CreatedByUserId = user,
                            CreationDate = DateTime.Now,
                            CurrencyID = mainCurrency.ID
                        });
                        await _context.SaveChangesAsync();
                        mainCurrencyAccount = newAccount.Entity;
                    }
                    
                    mainCurrencyAccount.Balance += amount;
                    await _context.JournalEntries.AddAsync(new Models.Accounting.JournalEntry()
                    {
                        AccountBalanceID = mainCurrencyAccount.ID,
                        Balance = mainCurrencyAccount.Balance,
                        CreatedByUserId = user,
                        CreationDate = DateTime.Now,
                        Credit = amount,
                        Remarks = remarks,
                        TransactionTypeID = 15
                    });

                    mainCurrencyAccount.Balance -= amount;
                    await _context.JournalEntries.AddAsync(new Models.Accounting.JournalEntry()
                    {
                        AccountBalanceID = mainCurrencyAccount.ID,
                        Balance = mainCurrencyAccount.Balance,
                        CreatedByUserId = user,
                        CreationDate = DateTime.Now,
                        Debit = amount,
                        Remarks = remarks,
                        TransactionTypeID = 15
                    });

                    if (treasureAccountBalance == null)
                    {
                        var newAccount = await _context.AccountBalances.AddAsync(new Models.Accounts.AccountBalance()
                        {
                            AccountID = treasureId,
                            CreatedByUserId = user,
                            CreationDate = DateTime.Now,
                            CurrencyID = mainCurrency.ID
                        });
                        await _context.SaveChangesAsync();
                        treasureAccountBalance = newAccount.Entity;
                    }

                    treasureAccountBalance.Balance -= amount;
                    await _context.JournalEntries.AddAsync(new Models.Accounting.JournalEntry()
                    {
                        AccountBalanceID = treasureAccountBalance.ID,
                        Balance = treasureAccountBalance.Balance,
                        CreatedByUserId = user,
                        CreationDate = DateTime.Now,
                        Debit = amount,
                        Remarks = remarks,
                        TransactionTypeID = 15
                    });

                    await _context.Salery.AddAsync(new Models.Accounting.MonthlySalery()
                    {
                        EmployeeID = id,
                        TreasureAccountID = treasureId,
                        CreatedByUserId = user,
                        CreationDate = DateTime.Now,
                        Month = month,
                        GivenAmount = amount,
                        Remarks = remarks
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

        [HttpGet("GetEmployeeSalery")]
        public async Task<ActionResult> GetEmployeeSalery(int accountId)
        {
            var data = await _context.Salery
                .Include(x => x.Employee)
                .Where(x => x.EmployeeID == accountId)
                .OrderByDescending(x => x.CreationDate)
                .Select(x => new
                {
                    EmployeeName = x.Employee.Name,
                    TreasureAccountName = x.TreasureAccount == null ? null : x.TreasureAccount.Name,
                    Month = x.Month,
                    Amount = x.GivenAmount,
                    Remarks = x.Remarks,
                    Date = x.CreationDate
                })
                .ToListAsync();
            return Ok(data);
        }

        [HttpGet("GetItemPrices")]
        public async Task<ActionResult> GetItemPrices()
        {
            var data = await _context.Items
                .Where(x => x.IsActive)
                .OrderBy(x => x.NativeName)
                .Select(x => new
                {
                    ItemId = x.ID,
                    ItemName = x.NativeName,
                    ItemCode = x.SKU,
                    ItemImage = x.ImageName,
                    Price = _context.ItemsPrices
                        .Where(p => p.ItemID == x.ID)
                        .OrderByDescending(p => p.CreationDate)
                        .ThenByDescending(p => p.ID)
                        .Select(p => p.SalePrice)
                        .FirstOrDefault()
                })
                .ToListAsync();
            return Ok(data);
        }

        [HttpPost("SaveItemPrice")]
        public async Task<IActionResult> SaveItemPrice(int itemId, decimal price)
        {
            if(!await _context.Items.AnyAsync(x => x.ID == itemId && x.IsActive))
            {
                return BadRequest("صحیح جنس انتخاب کړئ.");
            }
            else if(price < 0)
            {
                return BadRequest("قیمت باید منفي نه وي.");
            }
            else
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    var user = _accessor.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier).Value;
                    await _context.ItemsPrices.AddAsync(new Models.Inventory.ItemPrice()
                    {
                        CreatedByUserId = user,
                        CreationDate = DateTime.Now,
                        ItemID = itemId,
                        SalePrice = price,
                        Remarks = "د اجناسو د قیمتونو له پاڼي څخه قیمت ثبت سو."
                    });
                    await _context.UserHistories.AddAsync(new Models.Identity.UserHistory()
                    {
                        CreatedByUserId = user,
                        CreationDate = DateTime.Now,
                        Details = $"د {itemId} جنس قیمت تغیر سو.",
                        ModelName = "د اجناسو قیمتونه"
                    });
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                    return Ok();
                }
                catch(Exception ex)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(ex.Message);
                }
            }
        }
    }
}
