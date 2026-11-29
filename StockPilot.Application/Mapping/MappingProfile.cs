using AutoMapper;
using StockPilot.Application.DTOs.Brands;
using StockPilot.Application.DTOs.Categories;
using StockPilot.Application.DTOs.Masters;
using StockPilot.Application.DTOs.Products;
using StockPilot.Domain.Entities.Masters;

namespace StockPilot.Application.Mapping;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<Country, CountryDto>();
        CreateMap<CreateCountryDto, Country>();

        CreateMap<State, StateDto>()
            .ForMember(d => d.CountryName, o => o.MapFrom(s => s.Country.Name));
        CreateMap<CreateStateDto, State>();

        CreateMap<City, CityDto>()
            .ForMember(d => d.StateName, o => o.MapFrom(s => s.State.Name));
        CreateMap<CreateCityDto, City>();

        CreateMap<UnitOfMeasure, UnitOfMeasureDto>();
        CreateMap<CreateUnitOfMeasureDto, UnitOfMeasure>();

        CreateMap<Category, CategoryDto>()
            .ForMember(d => d.ParentCategoryName, o => o.MapFrom(s => s.ParentCategory != null ? s.ParentCategory.Name : null));
        CreateMap<CreateCategoryDto, Category>();
        CreateMap<UpdateCategoryDto, Category>();

        CreateMap<Brand, BrandDto>();
        CreateMap<CreateBrandDto, Brand>();
        CreateMap<UpdateBrandDto, Brand>();

        CreateMap<Product, ProductDto>()
            .ForMember(d => d.CategoryName, o => o.MapFrom(s => s.Category.Name))
            .ForMember(d => d.BrandName, o => o.MapFrom(s => s.Brand != null ? s.Brand.Name : null))
            .ForMember(d => d.UnitOfMeasureName, o => o.MapFrom(s => s.UnitOfMeasure.Name))
            .ForMember(d => d.UnitAbbreviation, o => o.MapFrom(s => s.UnitOfMeasure.Abbreviation));
        CreateMap<CreateProductDto, Product>();
        CreateMap<UpdateProductDto, Product>();
    }
}
