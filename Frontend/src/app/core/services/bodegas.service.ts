import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, shareReplay } from 'rxjs';
import { BodegaDto } from '../models/api.models';
import { aParametros, urlApi } from './api-url';

@Injectable({ providedIn: 'root' })
export class BodegasService {
  private readonly http = inject(HttpClient);
  private activas$?: Observable<BodegaDto[]>;

  listar(activa?: boolean | null): Observable<BodegaDto[]> {
    return this.http.get<BodegaDto[]>(urlApi('/api/bodegas'), { params: aParametros({ activa }) });
  }

  /** Bodegas activas (cambian poco; se reutiliza la respuesta durante la sesion de la pagina). */
  activas(): Observable<BodegaDto[]> {
    this.activas$ ??= this.listar(true).pipe(shareReplay({ bufferSize: 1, refCount: false }));
    return this.activas$;
  }
}
