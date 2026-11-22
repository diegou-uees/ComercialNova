import { Component, ElementRef, OnDestroy, effect, input, viewChild } from '@angular/core';
import { BarController, BarElement, CategoryScale, Chart, LinearScale, Tooltip } from 'chart.js';
import { DineroPipe } from '../../shared/pipes/dinero.pipe';
import { PuntoVentas } from './dashboard.service';

Chart.register(BarController, BarElement, CategoryScale, LinearScale, Tooltip);

/** Grafico de barras de ventas por dia. Incluye una tabla equivalente para lectores de pantalla. */
@Component({
  selector: 'cn-grafico-ventas',
  imports: [DineroPipe],
  template: `
    <div class="contenedor">
      <canvas #lienzo role="img" [attr.aria-label]="'Gráfico de ventas por día, ' + serie().length + ' días. Detalle en la tabla siguiente.'"></canvas>
    </div>
    <table class="sr-only">
      <caption>Ventas por día</caption>
      <thead><tr><th scope="col">Día</th><th scope="col">Pedidos</th><th scope="col">Total</th></tr></thead>
      <tbody>@for (p of serie(); track p.dia) { <tr><td>{{ p.dia }}</td><td>{{ p.pedidos }}</td><td>{{ p.total | dinero }}</td></tr> }</tbody>
    </table>
  `,
  styles: `.contenedor { position: relative; height: 260px; }`,
})
export class GraficoVentasComponent implements OnDestroy {
  readonly serie = input.required<PuntoVentas[]>();
  private readonly lienzo = viewChild.required<ElementRef<HTMLCanvasElement>>('lienzo');
  private grafico?: Chart<'bar'>;

  constructor() {
    effect(() => {
      const datos = this.serie();
      const etiquetas = datos.map((p) => p.dia.slice(8, 10) + '/' + p.dia.slice(5, 7));
      const valores = datos.map((p) => p.total);
      if (this.grafico) {
        this.grafico.data.labels = etiquetas;
        this.grafico.data.datasets[0].data = valores;
        this.grafico.update();
        return;
      }
      this.grafico = new Chart(this.lienzo().nativeElement, {
        type: 'bar',
        data: { labels: etiquetas, datasets: [{ label: 'Ventas (USD)', data: valores, backgroundColor: '#24508f', borderRadius: 4, maxBarThickness: 28 }] },
        options: {
          responsive: true, maintainAspectRatio: false, animation: false,
          plugins: { tooltip: { callbacks: { label: (c) => `$ ${Number(c.parsed.y).toFixed(2)}` } } },
          scales: { y: { beginAtZero: true, ticks: { callback: (v) => `$${v}` } }, x: { grid: { display: false } } },
        },
      });
    });
  }

  ngOnDestroy(): void {
    this.grafico?.destroy();
  }
}
