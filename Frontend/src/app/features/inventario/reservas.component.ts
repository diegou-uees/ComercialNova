import { Component, OnInit, OnDestroy, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatTableModule } from '@angular/material/table';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { RouterLink } from '@angular/router';
import { Subscription } from 'rxjs';
import { ESTADOS_RESERVA, EstadoReserva, BodegaDto } from '../../core/models/api.models';
import { ErrorApi, aErrorApi } from '../../core/services/error-api';
import { aParametros, urlApi } from '../../core/services/api-url';
import { BodegasService } from '../../core/services/bodegas.service';
import { EncabezadoPaginaComponent } from '../../shared/components/encabezado-pagina/encabezado-pagina.component';
import { EstadoChipComponent } from '../../shared/components/estado-chip/estado-chip.component';
import { EstadoVacioComponent } from '../../shared/components/estado-vacio/estado-vacio.component';
import { PanelErrorComponent } from '../../shared/components/panel-error/panel-error.component';
import { FechaPipe } from '../../shared/pipes/fecha.pipe';
import { PRESENTACION_RESERVA } from '../../shared/estados';
import { inicioDiaEcuador, finDiaEcuador } from './fechas';
interface Fila { reserva_id:number; pedido_id:number; estado_pedido:string; cliente:string; sku:string; producto:string; cantidad:number; bodega:string; fecha_reserva:string; fecha_vencimiento:string; estado:EstadoReserva; pagado:boolean; }
interface Resultado { items:Fila[]; conteo:Partial<Record<EstadoReserva,number>>; total:number; }
@Component({selector:'cn-reservas', imports:[FormsModule,RouterLink,MatTableModule,MatPaginatorModule,MatButtonToggleModule,MatButtonModule,MatIconModule,MatFormFieldModule,MatInputModule,MatSelectModule,EncabezadoPaginaComponent,PanelErrorComponent,EstadoChipComponent,EstadoVacioComponent,FechaPipe],templateUrl:'./reservas.component.html'})
export class ReservasComponent implements OnInit, OnDestroy {
 private http=inject(HttpClient); private servicioBodegas=inject(BodegasService); private consulta?:Subscription; private otras=new Subscription(); private reloj?:ReturnType<typeof setInterval>;
 protected ahora=signal(Date.now()); protected estados=ESTADOS_RESERVA; protected presentacion=PRESENTACION_RESERVA;
 protected columnas=['pedidoId','cliente','producto','cantidad','bodega','fechaReserva','fechaVencimiento','estado'];
 protected datos=signal<Fila[]>([]); protected conteo=signal<Partial<Record<EstadoReserva,number>>>({}); protected total=signal(0); protected bodegas=signal<BodegaDto[]>([]);
 protected filtroEstado=signal<EstadoReserva|'TODAS'>('ACTIVA'); protected cargando=signal(false); protected exportando=signal(false); protected error=signal<ErrorApi|null>(null); protected aviso=signal('');
 protected busqueda=''; protected bodegaId:number|null=null; protected desde=''; protected hasta=''; protected pagina=0; protected tamano=20;
 private aplicado={busqueda:'',bodegaId:null as number|null,desde:null as string|null,hasta:null as string|null};
 ngOnInit(){this.otras.add(this.servicioBodegas.listar(null).subscribe({next:b=>this.bodegas.set(b),error:()=>this.aviso.set('No se pudo cargar el catálogo de bodegas.')}));this.reloj=setInterval(()=>this.ahora.set(Date.now()),1000);this.cargar();}
 ngOnDestroy(){this.consulta?.unsubscribe();this.otras.unsubscribe();clearInterval(this.reloj);}
 protected totalTodas(){return Object.values(this.conteo()).reduce((a,b)=>a+(b??0),0);}
 protected aplicar(){if(this.desde&&this.hasta&&this.desde>this.hasta){this.aviso.set('La fecha inicial no puede superar la final.');return;}this.aviso.set('');this.aplicado={busqueda:this.busqueda,bodegaId:this.bodegaId,desde:inicioDiaEcuador(this.desde),hasta:finDiaEcuador(this.hasta)};this.pagina=0;this.cargar();}
 protected limpiar(){this.busqueda='';this.bodegaId=null;this.desde='';this.hasta='';this.aplicar();}
 protected cambiarFiltro(v:EstadoReserva|'TODAS'){this.filtroEstado.set(v);this.pagina=0;this.cargar();}
 protected cambiarPagina(e:PageEvent){this.pagina=e.pageIndex;this.tamano=e.pageSize;this.cargar();}
 private parametros(){return aParametros({...this.aplicado,estado:this.filtroEstado()==='TODAS'?null:this.filtroEstado(),pagina:this.pagina+1,tamano:this.tamano});}
 cargar(){this.consulta?.unsubscribe();this.cargando.set(true);this.error.set(null);this.consulta=this.http.get<Resultado>(urlApi('/api/inventario/reservas'),{params:this.parametros()}).subscribe({next:r=>{this.datos.set(r.items);this.conteo.set(r.conteo);this.total.set(r.total);this.cargando.set(false);if(this.pagina>0&&this.pagina*this.tamano>=r.total){this.pagina=0;this.cargar();}},error:e=>{this.error.set(aErrorApi(e));this.cargando.set(false);}});}
 protected restante(r:Fila){if(r.estado!=='ACTIVA')return '';if(r.pagado)return 'Pagado · pendiente de entrega';const s=Math.ceil((Date.parse(r.fecha_vencimiento)-this.ahora())/1000);if(s<=0)return 'Pendiente de liberación';return `${Math.floor(s/60)} min ${s%60} s`;}
 protected exportar(){this.exportando.set(true);this.aviso.set('');this.otras.add(this.http.get(urlApi('/api/inventario/reservas/csv'),{params:this.parametros(),responseType:'blob'}).subscribe({next:b=>{const u=URL.createObjectURL(b);const a=document.createElement('a');a.href=u;a.download='reservas.csv';a.click();setTimeout(()=>URL.revokeObjectURL(u),1000);this.exportando.set(false);},error:()=>{this.exportando.set(false);this.aviso.set('No se pudo exportar. Verifique la sesión o reduzca los filtros a 10000 registros.');}}));}
}
