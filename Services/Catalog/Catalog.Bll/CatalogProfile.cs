using AutoMapper;
using Catalog.Domain;
namespace Catalog.Bll;
public sealed class CatalogProfile : Profile
{
    public CatalogProfile()
    {
        CreateMap<Game, GameDto>();
        CreateMap<Genre, ReferenceDto>(); CreateMap<Developer, ReferenceDto>(); CreateMap<Publisher, ReferenceDto>();
        CreateMap<Game, GameDetailsDto>()
            .ForCtorParam("DeveloperName", o => o.MapFrom(x => x.Developer.Name))
            .ForCtorParam("PublisherName", o => o.MapFrom(x => x.Publisher.Name))
            .ForCtorParam("Description", o => o.MapFrom(x => x.GameDetail == null ? null : x.GameDetail.Description))
            .ForCtorParam("ReleaseDate", o => o.MapFrom(x => x.GameDetail == null ? (DateOnly?)null : x.GameDetail.ReleaseDate))
            .ForCtorParam("Genres", o => o.MapFrom(x => x.GameGenres.Where(g => !g.Genre.IsDeleted).Select(g => g.Genre)));
        CreateMap<Genre, GenreWithGamesDto>()
            .ForCtorParam("Games", o => o.MapFrom(x => x.GameGenres.Select(g => g.Game)));
    }
}
