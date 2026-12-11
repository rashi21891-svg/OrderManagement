using OrderManagement.Business.DTOs.Products;
using OrderManagement.Business.Entities;
using OrderManagement.Business.Interfaces;

namespace OrderManagement.Business.Services;

public class ProductService : IProductService
{
    private readonly IUnitOfWork _unitOfWork;

    public ProductService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<List<ProductResponse>> GetAllProductsAsync()
    {
        var products = await _unitOfWork.Products.GetAllAsync();

        return products.Select(x => new ProductResponse
        {
            Id = x.Id,
            Name = x.Name,
            Price = x.Price,
            StockQuantity = x.StockQuantity
        }).ToList();
    }

    public async Task<ProductResponse?> GetProductByIdAsync(int id)
    {
        var product = await _unitOfWork.Products.GetByIdAsync(id);

        if (product == null)
            return null;

        return MapToResponse(product);
    }

    public async Task<ProductResponse> CreateProductAsync(
        CreateProductRequest request)
    {
        var product = new Product
        {
            Name = request.Name.Trim(),
            Price = request.Price,
            StockQuantity = request.StockQuantity
        };

        await _unitOfWork.Products.AddAsync(product);
        await _unitOfWork.SaveChangesAsync();

        return MapToResponse(product);
    }

    public async Task<ProductResponse?> UpdateProductAsync(
        int id,
        UpdateProductRequest request)
    {
        var product = await _unitOfWork.Products.GetByIdAsync(id);

        if (product == null)
            return null;

        product.Name = request.Name.Trim();
        product.Price = request.Price;
        product.StockQuantity = request.StockQuantity;

        _unitOfWork.Products.Update(product);

        await _unitOfWork.SaveChangesAsync();

        return MapToResponse(product);
    }

    private static ProductResponse MapToResponse(Product product)
    {
        return new ProductResponse
        {
            Id = product.Id,
            Name = product.Name,
            Price = product.Price,
            StockQuantity = product.StockQuantity
        };
    }
}