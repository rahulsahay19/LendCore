import { TestBed } from '@angular/core/testing';
import { MetadataFormComponent } from './metadata-form.component';

describe('MetadataFormComponent', () => {
  it('replaces Bank A desk code with Bank B risk category from metadata', async () => {
    await TestBed.configureTestingModule({ imports: [MetadataFormComponent] }).compileComponents();
    const fixture = TestBed.createComponent(MetadataFormComponent);

    fixture.componentRef.setInput('fields', [
      { key: 'deskCode', label: 'Desk code', type: 'text', required: true },
    ]);
    fixture.detectChanges();
    await fixture.whenStable();
    expect(fixture.nativeElement.textContent).toContain('Desk code');
    expect(fixture.componentInstance.form.contains('deskCode')).toBe(true);

    fixture.componentRef.setInput('fields', [
      {
        key: 'riskCategory',
        label: 'Risk category',
        type: 'select',
        required: true,
        options: ['LOW', 'MEDIUM', 'HIGH'],
      },
    ]);
    fixture.detectChanges();
    await fixture.whenStable();

    expect(fixture.nativeElement.textContent).not.toContain('Desk code');
    expect(fixture.nativeElement.textContent).toContain('Risk category');
    expect(fixture.componentInstance.form.contains('deskCode')).toBe(false);
    expect(fixture.componentInstance.form.contains('riskCategory')).toBe(true);
  });
});
