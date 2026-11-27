import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { urlApi } from './api-url';
export interface Parametro { clave:string; valor:string; descripcion:string|null; }
@Injectable({providedIn:'root'})
export class ParametrosOperativosService {
 private http=inject(HttpClient);
 cargar(){return this.http.get<Parametro[]>(urlApi('/api/parametros')).pipe(tap(ps=>{
  for(const p of ps){switch(p.clave){
   case 'STOCK_BAJO_UMBRAL': environment.umbralStockBajo=Number(p.valor);break;
   case 'ALERTA_VENCIMIENTO_MINUTOS': environment.minutosAlertaVencimiento=Number(p.valor);break;
   case 'DASHBOARD_MAX_PAGINAS': environment.maxPaginasDashboard=Number(p.valor);break;
   case 'RESERVAS_MAX_PEDIDOS': environment.maxPedidosVistaReservas=Number(p.valor);break;
   case 'ZONA_HORARIA': environment.zonaHoraria=p.valor;break;
  }}
 }));}
 guardar(clave:string,valor:string){return this.http.put<void>(urlApi('/api/parametros/'+encodeURIComponent(clave)),{valor});}
}
