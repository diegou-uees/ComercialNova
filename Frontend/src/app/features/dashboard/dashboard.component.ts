import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { environment } from '../../../environments/environment';
import { DEPENDENCIAS_PENDIENTES } from '../../core/models/pendientes.models';
import { EncabezadoPaginaComponent } from '../../shared/components/encabezado-pagina/encabezado-pagina.component';
import { EstadoChipComponent } from '../../shared/components/estado-chip/estado-chip.component';
import { DineroPipe } from '../../shared/pipes/dinero.pipe';
import { FechaPipe } from '../../shared/pipes/fecha.pipe';
import { DashboardService, ResumenDashboard } from './dashboard.service';
import { GraficoVentasComponent } from './grafico-ventas.component';

/** Pantalla 2. Todos los indicadores provienen de la API; cada uno muestra su propio error si falla. */
@Component({
  selector: 'cn-dashboard',
  imports: [FormsModule, RouterLink, MatButtonModule, MatButtonToggleModule, MatIconModule, EncabezadoPaginaComponent,
    EstadoChipComponent, GraficoVentasComponent, DineroPipe, FechaPipe],
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.scss',
})
export class DashboardComponent implements OnInit {
  private readonly servicio = inject(DashboardService);

  protected readonly resumen = signal<ResumenDashboard | null>(null);
  protected readonly dias = signal(30);
  protected readonly actualizado = signal<Date | null>(null);
  protected readonly umbral = environment.umbralStockBajo;
  protected readonly ventanaAlerta = environment.minutosAlertaVencimiento;
  protected readonly dependencia = DEPENDENCIAS_PENDIENTES['dashboard'];

  ngOnInit(): void {
    this.cargar();
  }

  cargar(): void {
    this.servicio.resumen(this.dias()).subscribe((r) => {
      this.resumen.set(r);
      this.actualizado.set(new Date());
    });
  }

  protected cambiarPeriodo(dias: number): void {
    this.dias.set(dias);
    this.cargar();
  }
}
