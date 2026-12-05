using Estrella.Application.Consultas;
using Estrella.Application.Uso;

namespace Estrella.Web.ViewModels;

public sealed record RankingUso(string Titulo, IReadOnlyList<RecursoUso> Recursos, RangoCalendario Periodo);
public sealed record PanelDistribucionUso(string Titulo, IReadOnlyList<DistribucionUso> Items);
