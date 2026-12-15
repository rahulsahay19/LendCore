import { Component, effect, input, output } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { FieldDefinition } from '../core/models';

@Component({
  selector: 'app-metadata-form',
  imports: [ReactiveFormsModule],
  template: `
    <form class="dynamic-form" [formGroup]="form">
      @for (field of fields(); track field.key) {
        <label class="field">
          <span>{{ field.label }} @if (field.required) {<em>*</em>}</span>
          @if (field.type === 'select') {
            <select [formControlName]="field.key">
              <option value="">Select {{ field.label.toLowerCase() }}</option>
              @for (option of field.options; track option) {<option [value]="option">{{ option }}</option>}
            </select>
          } @else {
            <input [formControlName]="field.key" [placeholder]="field.label" />
          }
          @if (form.controls[field.key]?.touched && form.controls[field.key]?.invalid) {
            <small>{{ field.label }} is required</small>
          }
        </label>
      }
    </form>
  `,
  styles: `
    .dynamic-form { display: grid; gap: 1rem; }
    .field { display: grid; gap: .45rem; color: var(--ink-700); font-size: .82rem; font-weight: 650; }
    .field span { display: flex; gap: .2rem; }
    em { color: var(--danger); font-style: normal; }
    input, select { width: 100%; border: 1px solid var(--line); border-radius: 8px; padding: .78rem .85rem; background: white; color: var(--ink-900); font: inherit; font-weight: 450; outline: none; }
    input:focus, select:focus { border-color: var(--blue-500); box-shadow: 0 0 0 3px color-mix(in srgb, var(--blue-500) 14%, transparent); }
    small { color: var(--danger); font-weight: 500; }
  `,
})
export class MetadataFormComponent {
  readonly fields = input.required<FieldDefinition[]>();
  readonly valueChange = output<Record<string, string | null>>();
  form = new FormGroup<Record<string, FormControl<string | null>>>({});

  constructor() {
    effect(() => {
      const controls: Record<string, FormControl<string | null>> = {};
      for (const field of this.fields()) {
        controls[field.key] = new FormControl('', field.required ? Validators.required : []);
      }
      this.form = new FormGroup(controls);
      this.valueChange.emit(this.form.getRawValue());
      this.form.valueChanges.subscribe(() => this.valueChange.emit(this.form.getRawValue()));
    });
  }

  markTouched(): void {
    this.form.markAllAsTouched();
  }

  get valid(): boolean {
    return this.form.valid;
  }
}

