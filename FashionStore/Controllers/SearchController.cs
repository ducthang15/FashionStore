
using FashionStore.Repository;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public class SearchController : Controller
{
    private readonly fashionDbContext _context;

    public SearchController(fashionDbContext context)
    {
        _context = context;
    }

    private readonly Dictionary<string, string> categoryAlias = new()
    {
        { "shoe", "giày" },
        { "shoes", "giày" },
        { "shirt", "sơ mi" },
        { "vest", "suit" },
        { "vests", "suit" },
        { "pant", "quần" },
        { "pants", "quần" },
        { "trouser", "quần" },
        { "trousers", "quần" },
        { "tuxedo", "vest cưới" },
        { "cufflink", "khuy măng sét" },
        { "cufflinks", "khuy măng sét" },
        { "coat", "măng tô" },
        { "fabric", "vải" },
        { "fabrics", "vải" },
        { "blazer", "áo khoác ngoài" }
    };

    [HttpGet]
    public async Task<IActionResult> LiveSearch(string keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword) || keyword.Trim().Length < 2)
        {
            return Json(new List<object>());
        }

        string lowerKeyword = keyword.Trim().ToLower();

        // Chuyển từ khóa tiếng Anh sang danh mục tiếng Việt
        var alias = categoryAlias
            .FirstOrDefault(x => x.Key == lowerKeyword);

        if (!string.IsNullOrEmpty(alias.Key))
        {
            lowerKeyword = alias.Value;
        }

        // Tìm sản phẩm
        var productData = await _context.Products
            .Where(p =>
                (p.ProductName != null &&
                 p.ProductName.ToLower().Contains(lowerKeyword))

                ||

                (p.Description != null &&
                 p.Description.ToLower().Contains(lowerKeyword))

                ||

                (p.Category != null &&
                 p.Category.CategoryName != null &&
                 p.Category.CategoryName.ToLower().Contains(lowerKeyword))
            )
            .Take(10)
            .Select(p => new
            {
                title = p.ProductName,
                url = "/product/" + p.Slug,
                image = p.ImageUrl,
                price = p.Price
            })
            .ToListAsync();

        // Định dạng giá sau khi truy vấn SQL hoàn tất
        var products = productData.Select(p => new
        {
            title = p.title,
            url = p.url,
            image = p.image,
            type = "Product",
            price = p.price > 0
                ? p.price.ToString("N0") + " ₫"
                : "Contact"
        }).ToList();

        // Tìm bài viết
        var blogData = await _context.News
            .Where(b =>
                b.Title != null &&
                b.Title.ToLower().Contains(lowerKeyword)
            )
            .Take(4)
            .Select(b => new
            {
                title = b.Title,
                url = "/blog/details/" + b.Slug,
                image = b.ImageUrl
            })
            .ToListAsync();

        var blogs = blogData.Select(b => new
        {
            title = b.title,
            url = b.url,
            image = b.image,
            type = "Article",
            price = ""
        }).ToList();

        // Gộp kết quả
        var results = products
            .Cast<object>()
            .Concat(blogs.Cast<object>())
            .ToList();

        return Json(results);
    }
}
